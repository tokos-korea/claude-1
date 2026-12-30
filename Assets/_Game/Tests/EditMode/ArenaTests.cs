using NUnit.Framework;
using UnityEngine;

namespace Dawn.Tests
{
    public sealed class ArenaTests
    {
        [Test]
        public void KeepsEveryoneInside()
        {
            var arena = new Arena();
            arena.Reset(10);
            Assert.LessOrEqual(arena.Resolve(new Vector3(50, 3, 50), 0.5f).magnitude, 9.501f);
            Assert.AreEqual(0, arena.Resolve(new Vector3(1, 3, 1), 0.5f).y);
        }

        [Test]
        public void PushesOutOfObstaclesEvenFromTheCenter()
        {
            var arena = new Arena();
            arena.Reset(10);
            arena.AddObstacle(new Vector3(3, 0, 0), 1);
            Assert.IsFalse(arena.Hits(arena.Resolve(new Vector3(3.2f, 0, 0), 0.5f), 0.49f));
            Assert.IsFalse(arena.Hits(arena.Resolve(new Vector3(3, 0, 0), 0.5f), 0.49f));
        }

        [Test]
        public void SpawnPointsAreFreeAndAwayFromThePlayer()
        {
            var arena = new Arena();
            arena.Reset(13);
            arena.AddObstacle(new Vector3(6, 0, 0), 0.8f);
            var random = new System.Random(3);
            for (int i = 0; i < 300; i++)
            {
                Vector3 p = arena.SpawnPoint(random, new Vector3(0, 0, -4), 6);
                Assert.IsFalse(arena.Hits(p, 0.9f));
                Assert.GreaterOrEqual(Vector3.Distance(p, new Vector3(0, 0, -4)), 5);
            }
        }
    }
}
