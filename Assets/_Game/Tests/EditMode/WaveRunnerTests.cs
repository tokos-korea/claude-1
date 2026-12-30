using NUnit.Framework;

namespace Dawn.Tests
{
    public sealed class WaveRunnerTests
    {
        private static WaveDefinition Wave() => new WaveDefinition
        {
            maxAlive = 2,
            interval = 0.5f,
            groups = new[]
            {
                new WaveDefinition.Group { kind = EnemyKind.Shade, count = 3 },
                new WaveDefinition.Group { kind = EnemyKind.Brute, count = 1 }
            }
        };

        [Test]
        public void SpawnsEveryEnemyExactlyOnce()
        {
            var runner = new WaveRunner(Wave(), new System.Random(1));
            int shades = 0, brutes = 0;
            for (int i = 0; i < 20; i++)
                if (runner.TrySpawn(1, 0, out EnemyKind kind))
                {
                    if (kind == EnemyKind.Shade) shades++;
                    else brutes++;
                }
            Assert.AreEqual(3, shades);
            Assert.AreEqual(1, brutes);
            Assert.IsFalse(runner.IsCleared(1));
            Assert.IsTrue(runner.IsCleared(0));
        }

        [Test]
        public void WaitsForTheIntervalAndTheAliveLimit()
        {
            var runner = new WaveRunner(Wave(), new System.Random(1));
            Assert.IsTrue(runner.TrySpawn(0.01f, 0, out _));
            Assert.IsFalse(runner.TrySpawn(0.1f, 1, out _));
            Assert.IsFalse(runner.TrySpawn(5, 2, out _));
            Assert.IsTrue(runner.TrySpawn(0.1f, 1, out _));
        }
    }
}
