using NUnit.Framework;
using UnityEngine;

namespace Dawn.Tests
{
    public sealed class CombatMathTests
    {
        private static bool InArc(float degrees, float distance, float arc = 90, float radius = 0.1f) =>
            CombatMath.InArc(Vector3.zero, Vector3.forward, 3, arc, Quaternion.Euler(0, degrees, 0) * Vector3.forward * distance, radius);

        [Test]
        public void ArcChecksAngleAndDistance()
        {
            Assert.IsTrue(InArc(0, 2));
            Assert.IsTrue(InArc(40, 2));
            Assert.IsFalse(InArc(60, 2));
            Assert.IsFalse(InArc(0, 3.2f));
        }

        [Test]
        public void BodySizeCountsTowardsTheHit()
        {
            Assert.IsTrue(InArc(0, 3.8f, 90, 1));
            Assert.IsTrue(InArc(60, 2, 90, 0.8f));
        }

        [Test]
        public void TouchingEnemiesAndFullCirclesAlwaysHit()
        {
            Assert.IsTrue(InArc(180, 0.3f));
            Assert.IsTrue(InArc(180, 2.5f, 360));
        }

        [Test]
        public void HeightIsIgnored() =>
            Assert.IsTrue(CombatMath.InArc(Vector3.zero, Vector3.forward, 3, 90, new Vector3(0, 9, 2), 0.1f));
    }
}
