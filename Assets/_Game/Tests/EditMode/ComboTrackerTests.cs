using NUnit.Framework;

namespace Dawn.Tests
{
    public sealed class ComboTrackerTests
    {
        [Test]
        public void StepsAdvanceAndWrap()
        {
            var combo = new ComboTracker(3, 0.4f);
            Assert.AreEqual(0, combo.Begin());
            Assert.AreEqual(1, combo.Begin());
            Assert.AreEqual(2, combo.Begin());
            Assert.AreEqual(0, combo.Begin());
        }

        [Test]
        public void WaitingTooLongRestartsTheCombo()
        {
            var combo = new ComboTracker(3, 0.4f);
            combo.Begin();
            combo.TickIdle(0.3f);
            Assert.AreEqual(1, combo.Next);
            combo.TickIdle(0.2f);
            Assert.AreEqual(0, combo.Next);
        }
    }
}
