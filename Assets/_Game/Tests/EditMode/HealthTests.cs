using NUnit.Framework;

namespace Dawn.Tests
{
    public sealed class HealthTests
    {
        [Test]
        public void DamageStopsAtZeroAndReportsWhatWasDealt()
        {
            var health = new Health(50);
            Assert.AreEqual(30, health.Damage(30));
            Assert.AreEqual(20, health.Damage(100));
            Assert.IsTrue(health.Dead);
            Assert.AreEqual(0, health.Damage(5));
        }

        [Test]
        public void HealNeverPassesMaxAndCannotRevive()
        {
            var health = new Health(50);
            health.Damage(10);
            health.Heal(100);
            Assert.AreEqual(50, health.Current);
            health.Damage(50);
            health.Heal(20);
            Assert.IsTrue(health.Dead);
            health.Refill();
            Assert.AreEqual(1, health.Ratio);
        }

        [Test]
        public void NegativeAmountsDoNothing()
        {
            var health = new Health(50);
            health.Damage(-10);
            health.Damage(20);
            health.Heal(-10);
            Assert.AreEqual(30, health.Current);
        }

        [Test]
        public void ThreeCellsMeanThreeHits()
        {
            var health = new Health(3);
            health.Damage(1);
            health.Damage(1);
            Assert.IsFalse(health.Dead);
            health.Damage(1);
            Assert.IsTrue(health.Dead);
        }
    }
}
