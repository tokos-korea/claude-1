using System.Collections.Generic;
using System.Linq;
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
            _run = new RunState(_feel, 3);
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

        private UpgradeDefinition Upgrade(UpgradeKind kind, int levels, UpgradeSlot slot = UpgradeSlot.Aura)
        {
            var upgrade = Make<UpgradeDefinition>();
            upgrade.kind = kind;
            upgrade.slot = slot;
            upgrade.countName = "수";
            upgrade.levels = new UpgradeLevel[levels];
            for (int i = 0; i < levels; i++) upgrade.levels[i] = new UpgradeLevel { count = i + 1, damage = 10 * (i + 1), radius = 2 };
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
        public void SwordUpgradesChangeOnlyTheirOwnPart()
        {
            var light = new AttackStep { damage = 20, range = 3, arc = 140 };
            var heavy = new AttackStep { damage = 40, range = 4, arc = 300, heavy = true };
            UpgradeDefinition reach = Upgrade(UpgradeKind.Reach, 1), edge = Upgrade(UpgradeKind.Edge, 1);
            reach.levels[0] = new UpgradeLevel { count = 80, percent = 50 };
            edge.levels[0] = new UpgradeLevel { percent = 20 };
            _run.Take(reach);
            Assert.AreEqual(4.5f, _run.SwordRange(light), 0.001f);
            Assert.AreEqual(220, _run.SwordArc(light));
            Assert.AreEqual(360, _run.SwordArc(heavy), "한 바퀴를 넘지 않는다");
            Assert.AreEqual(20, _run.SwordDamage(light));
            _run.Take(edge);
            Assert.AreEqual(24, _run.SwordDamage(light), 0.001f);
            Assert.AreEqual(48, _run.SwordDamage(heavy), 0.001f, "세 번째 베기도 같은 비율로 오른다");
        }

        [Test]
        public void EachPickMovesToTheNextLevel()
        {
            UpgradeDefinition storm = Upgrade(UpgradeKind.Storm, 3);
            Assert.IsNull(_run.Current(UpgradeKind.Storm));
            for (int level = 1; level <= 3; level++)
            {
                _run.Take(storm);
                Assert.AreEqual(level, _run.Level(UpgradeKind.Storm));
                Assert.AreSame(storm.levels[level - 1], _run.Current(UpgradeKind.Storm));
            }
            _run.Take(storm);
            Assert.AreEqual(3, _run.Level(UpgradeKind.Storm), "마지막 단계를 넘지 않는다");
            Assert.AreEqual(1, _run.Owned.Count);
        }

        [Test]
        public void OfferSkipsMaxedUpgradesAndNeverRepeats()
        {
            var pool = new[] { Upgrade(UpgradeKind.Meteor, 1), Upgrade(UpgradeKind.Frost, 3), Upgrade(UpgradeKind.Storm, 3), Upgrade(UpgradeKind.Orbit, 2) };
            _run.Take(pool[0]);
            for (int seed = 0; seed < 50; seed++)
            {
                List<UpgradeDefinition> offer = _run.Offer(pool, 3, new System.Random(seed));
                Assert.AreEqual(3, offer.Count);
                CollectionAssert.AllItemsAreUnique(offer);
                CollectionAssert.DoesNotContain(offer, pool[0]);
            }
        }

        [Test]
        public void FusionAppearsOnlyAfterBothPartsAreReady()
        {
            UpgradeDefinition meteor = Upgrade(UpgradeKind.Meteor, 3), ember = Upgrade(UpgradeKind.Ember, 3), inferno = Upgrade(UpgradeKind.Inferno, 2);
            inferno.needsA = UpgradeKind.Meteor;
            inferno.needsB = UpgradeKind.Ember;
            inferno.needsLevel = 2;
            var pool = new[] { meteor, ember, inferno, Upgrade(UpgradeKind.Frost, 3), Upgrade(UpgradeKind.Storm, 3), Upgrade(UpgradeKind.Orbit, 3) };
            _run.Take(meteor);
            _run.Take(meteor);
            _run.Take(ember);
            for (int seed = 0; seed < 30; seed++) CollectionAssert.DoesNotContain(_run.Offer(pool, 3, new System.Random(seed)), inferno);
            _run.Take(ember);
            for (int seed = 0; seed < 30; seed++) CollectionAssert.Contains(_run.Offer(pool, 3, new System.Random(seed)), inferno);
        }

        [Test]
        public void ThreeSpellsAtMostAndTheyKeepTheirSlots()
        {
            UpgradeDefinition[] spells = new[] { UpgradeKind.Frost, UpgradeKind.Meteor, UpgradeKind.Storm, UpgradeKind.Vortex }.Select(k => Upgrade(k, 3, UpgradeSlot.Spell)).ToArray();
            UpgradeDefinition orbit = Upgrade(UpgradeKind.Orbit, 3, UpgradeSlot.Aura);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(i, _run.SpellSlot(spells[i].kind), "얻기 전에 들어갈 칸");
                _run.Take(spells[i]);
                if (i == 0) _run.Take(orbit);
            }
            _run.Take(spells[3]);
            Assert.AreEqual(0, _run.Level(UpgradeKind.Vortex));
            _run.Take(spells[1]);
            for (int i = 0; i < 3; i++) Assert.AreSame(spells[i], _run.SpellAt(i));
            Assert.IsTrue(_run.CanTake(spells[0]), "가진 마법은 단계를 올릴 수 있다");
            for (int seed = 0; seed < 50; seed++) CollectionAssert.DoesNotContain(_run.Offer(spells.Append(orbit).ToArray(), 3, new System.Random(seed)), spells[3]);
        }

        [Test]
        public void OfferAlwaysLetsYouLevelSomethingYouHave()
        {
            UpgradeDefinition orbit = Upgrade(UpgradeKind.Orbit, 3);
            UpgradeDefinition[] pool = new[] { UpgradeKind.Ember, UpgradeKind.Thunder, UpgradeKind.Gale, UpgradeKind.Mark, UpgradeKind.Whirl, UpgradeKind.Sun, UpgradeKind.Noon }.Select(k => Upgrade(k, 3)).Append(orbit).ToArray();
            _run.Take(orbit);
            for (int seed = 0; seed < 50; seed++) CollectionAssert.Contains(_run.Offer(pool, 3, new System.Random(seed)), orbit);
        }

        [Test]
        public void CardTextShowsNowAndNext()
        {
            UpgradeDefinition storm = Upgrade(UpgradeKind.Storm, 3);
            List<UpgradeText.Row> fresh = UpgradeText.Rows(storm, 0);
            Assert.AreEqual("", fresh[0].Now);
            Assert.AreEqual("1개", fresh[0].Next);
            List<UpgradeText.Row> second = UpgradeText.Rows(storm, 1);
            Assert.AreEqual(3, second.Count);
            Assert.AreEqual("1개", second[0].Now);
            Assert.AreEqual("2개", second[0].Next);
            Assert.IsTrue(second[1].Changed);
            Assert.IsFalse(second[2].Changed);
        }
    }
}
