using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Dawn.Tests
{
    public sealed class RunStateTests
    {
        private FeelSettings _feel;
        private RunState _run;
        private readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _feel = Make<FeelSettings>();
            _feel.hitsPerMultiplier = 10;
            _feel.maxMultiplier = 3;
            _feel.chainWindow = 2;
            _run = new RunState(_feel);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in _made) Object.DestroyImmediate(item);
            _made.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            T item = ScriptableObject.CreateInstance<T>();
            _made.Add(item);
            return item;
        }

        private UpgradeDefinition Upgrade(UpgradeKind kind, float value, int max)
        {
            var upgrade = Make<UpgradeDefinition>();
            upgrade.kind = kind;
            upgrade.value = value;
            upgrade.maxStacks = max;
            return upgrade;
        }

        private void Hit(int times)
        {
            for (int i = 0; i < times; i++) _run.RegisterHit();
        }

        [Test]
        public void MultiplierGrowsWithChainUpToTheCap()
        {
            Assert.AreEqual(1, _run.Multiplier);
            Hit(10);
            Assert.AreEqual(2, _run.Multiplier);
            Hit(90);
            Assert.AreEqual(3, _run.Multiplier);
            Assert.AreEqual(300, _run.RegisterKill(100));
            Assert.AreEqual(300, _run.Score);
            Assert.AreEqual(1, _run.Kills);
        }

        [Test]
        public void ChainBreaksAfterTheWindowAndKeepsTheBest()
        {
            Hit(12);
            _run.Tick(1.9f);
            Assert.AreEqual(12, _run.Chain);
            _run.Tick(0.2f);
            Assert.AreEqual(0, _run.Chain);
            Assert.AreEqual(12, _run.BestChain);
        }

        [Test]
        public void UpgradesAddUp()
        {
            UpgradeDefinition damage = Upgrade(UpgradeKind.Damage, 0.2f, 4);
            _run.Take(damage);
            _run.Take(damage);
            _run.Take(Upgrade(UpgradeKind.Dash, 1, 2));
            Assert.AreEqual(1.4f, _run.DamageFactor, 0.001f);
            Assert.AreEqual(1, _run.ExtraDashes);
            Assert.AreEqual(1, _run.SpeedFactor);
        }

        [Test]
        public void OfferSkipsMaxedUpgradesAndNeverRepeats()
        {
            var pool = new[] { Upgrade(UpgradeKind.Damage, 0.2f, 1), Upgrade(UpgradeKind.Range, 0.2f, 3), Upgrade(UpgradeKind.Speed, 0.1f, 3), Upgrade(UpgradeKind.Dash, 1, 2) };
            _run.Take(pool[0]);
            for (int seed = 0; seed < 50; seed++)
            {
                List<UpgradeDefinition> offer = _run.Offer(pool, 3, new System.Random(seed));
                Assert.AreEqual(3, offer.Count);
                CollectionAssert.AllItemsAreUnique(offer);
                CollectionAssert.DoesNotContain(offer, pool[0]);
            }
        }
    }
}
