using System;
using NUnit.Framework;

namespace Dawn.Tests
{
    public sealed class SoundTests
    {
        [Test]
        public void EveryEffectIsAudibleAndDoesNotClip([Values] Sfx sfx) => Check(SoundBank.Effect(sfx), 12);

        [Test]
        public void MusicLoopsShareOneLength()
        {
            float[][] loops = { SoundBank.Calm(), SoundBank.Battle(), SoundBank.Boss(), SoundBank.Dawn() };
            foreach (float[] loop in loops)
            {
                Check(loop, SoundBank.LoopSeconds + 1);
                Assert.AreEqual(loops[0].Length, loop.Length);
            }
        }

        private static void Check(float[] data, float maxSeconds)
        {
            Assert.Greater(data.Length, 1000);
            Assert.Less(data.Length, maxSeconds * Synth.Rate);
            float peak = 0;
            foreach (float v in data)
            {
                if (float.IsNaN(v)) Assert.Fail("NaN");
                peak = Math.Max(peak, Math.Abs(v));
            }
            Assert.That(peak, Is.InRange(0.05f, 1f));
        }
    }
}
