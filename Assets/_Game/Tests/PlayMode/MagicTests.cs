using System.Collections;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dawn.Tests
{
    /// <summary>능력을 단계별로 실제로 써 보고 효과가 커지는지 잰다.</summary>
    public sealed class MagicTests : GameFixture
    {
        private ScriptedInput _input;
        /// <summary>피해의 합으로는 잴 수 없어서 아래에서 따로 확인하는 능력.</summary>
        private static readonly UpgradeKind[] TestedAlone = { UpgradeKind.Shield, UpgradeKind.Phoenix, UpgradeKind.Overcast, UpgradeKind.Execute, UpgradeKind.Reach, UpgradeKind.Edge };

        private IEnumerator Arena()
        {
            DevOptions.EmptyWaves = true;
            DevOptions.Upgrades = "Meteor1";
            yield return Load();
            _input = new ScriptedInput();
            Game.Input = _input;
            yield return Pass(1);
            _input.Confirm = true;
            yield return Until(() => Game.Director.State == GameState.Fighting, 20, "전투 시작");
        }

        /// <summary>능력 하나만 가지고 게임 시간 8초 동안 허수아비 무리와 싸워 준 피해를 잰다.</summary>
        private IEnumerator Measure(UpgradeDefinition upgrade, int level, System.Action<float> done)
        {
            Random.InitState(level * 31 + 5);
            Game.Horde.Clear();
            Game.Magic.Clear();
            Game.Run = new RunState(Game.Config.feel, Game.Config.magic.maxSpells);
            for (int i = 0; i < level; i++) Game.Run.Take(upgrade);
            if (upgrade.needsLevel > 0)
                foreach (UpgradeKind part in new[] { upgrade.needsA, upgrade.needsB })
                    for (int i = 0; i < 2; i++) Game.Run.Take(Game.Config.Upgrade(part));
            Game.Magic.Refresh();
            Game.Player.Health.Refill();
            Game.Player.Place(Vector3.zero, Vector3.forward);
            // 센 능력은 보통 적을 한 번에 여럿 쓰러뜨려 피해가 잘린다. 아주 튼튼한 복제본을 세운다.
            EnemyDefinition dummy = Object.Instantiate(Game.Config.Enemy(EnemyKind.Obelisk));
            dummy.health = 100000;
            for (int i = 0; i < 12; i++)
            {
                float r = i < 5 ? 2.6f : i < 9 ? 5 : 7;
                Vector3 at = Quaternion.Euler(0, i < 5 ? i * 72 : i < 9 ? i * 90 : i * 120, 0) * Vector3.forward * r;
                Game.Enemies.Add(new ObeliskEnemy(dummy, at, Game.Director.transform));
            }
            yield return Pass(1.1f);
            bool dash = upgrade.slot == UpgradeSlot.Dash;
            // 허수아비의 공격을 우연히 완벽하게 피하면 새벽빛이 터져 그 피해가 섞인다.
            if (dash)
                foreach (Enemy enemy in Game.Enemies) enemy.Freeze(20);
            // 진짜로 베면 검 피해가 섞이고 맞아서 끊기기도 한다. 같은 횟수의 베기만 알려 줘서 능력의 피해만 잰다.
            bool sword = upgrade.slot == UpgradeSlot.Attack || upgrade.kind == UpgradeKind.Shatter || upgrade.kind == UpgradeKind.SwordStorm;
            bool burst = upgrade.slot == UpgradeSlot.Burst || upgrade.kind == UpgradeKind.Supernova;
            int kills = 0;
            int swings = 0;
            _input.Aim = Vector3.forward * 5;
            float dealt = 0;
            float nextDash = 0;
            bool up = false;
            // 타격 멈칫 동안은 게임 시간이 흐르지 않는다. 프레임으로 세면 많이 때릴수록 손해로 나온다.
            for (float t = 0; t < 8; t += Time.deltaTime)
            {
                if (sword && t >= swings * 0.35f)
                {
                    swings++;
                    Game.Magic.OnSwing(Vector3.zero, Vector3.forward, swings % 3 == 0);
                    if (upgrade.kind == UpgradeKind.Reflect) Game.Magic.OnCut(1);
                    for (int i = 0; i < 5; i++) Game.Magic.OnHit(Game.Enemies[i]);
                }
                if (dash && t >= nextDash)
                {
                    nextDash = t + 0.7f;
                    up = !up;
                    _input.Dash = true;
                    if (upgrade.kind == UpgradeKind.Counter) Game.Magic.OnPerfectDodge();
                    _input.Move = up ? Vector2.up : Vector2.down;
                }
                if (upgrade.slot == UpgradeSlot.Spell || upgrade.slot == UpgradeSlot.Fusion) _input.Magic = 0;
                if (upgrade.kind == UpgradeKind.Stardust && t >= kills * 0.5f)
                {
                    kills++;
                    Game.Magic.OnKill(Game.Enemies[0]);
                }
                if (burst && t == 0)
                {
                    while (!Game.Player.BurstReady) Game.Player.GainLight(1);
                    _input.Burst = true;
                }
                _input.AttackHeld = upgrade.kind == UpgradeKind.Noon;
                Game.Player.Health.Refill();
                yield return null;
                foreach (Enemy enemy in Game.Enemies)
                {
                    dealt += enemy.Health.Max - enemy.Health.Current;
                    enemy.Health.Refill();
                }
            }
            _input.Move = Vector2.zero;
            _input.AttackHeld = false;
            Game.Horde.Clear();
            Object.Destroy(dummy);
            done(dealt);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EveryLevelHitsHarderThanTheLast([Values] UpgradeSlot slot)
        {
            yield return Arena();
            var report = new StringBuilder("[Dawn] 8초 동안 준 피해\n");
            var weak = new StringBuilder();
            foreach (UpgradeDefinition upgrade in Game.Config.upgrades.Where(u => u.slot == slot && !TestedAlone.Contains(u.kind)))
            {
                float before = 0;
                report.Append(upgrade.title);
                for (int level = 1; level <= upgrade.MaxLevel; level++)
                {
                    float dealt = 0;
                    yield return Measure(upgrade, level, d => dealt = d);
                    report.Append($"  {level}단계 {dealt:0}");
                    if (dealt <= before * 1.1f) weak.AppendLine($"{upgrade.title} {level}단계: {before:0} → {dealt:0}");
                    before = dealt;
                }
                report.AppendLine();
            }
            Debug.Log(report);
            Assert.IsEmpty(weak.ToString(), report.ToString());
        }

        /// <summary>허수아비 앞에서 평타를 한 번 휘둘러 준 피해를 잰다. 닿지 않으면 0.</summary>
        private IEnumerator Swing(UpgradeKind? kind, int level, float distance, System.Action<float> done)
        {
            Game.Horde.Clear();
            Game.Run = new RunState(Game.Config.feel, Game.Config.magic.maxSpells);
            for (int i = 0; i < level; i++) Game.Run.Take(Game.Config.Upgrade(kind.Value));
            EnemyDefinition dummy = Object.Instantiate(Game.Config.Enemy(EnemyKind.Obelisk));
            dummy.health = 100000;
            var enemy = new ObeliskEnemy(dummy, Vector3.zero, Game.Director.transform);
            Game.Enemies.Add(enemy);
            yield return Pass(1.1f);
            Game.Player.Place(enemy.Position + Vector3.back * (distance + enemy.Radius), Vector3.forward);
            Game.Player.Health.Refill();
            _input.Aim = enemy.Position;
            _input.AttackHeld = true;
            for (float t = 0; t < 0.3f && enemy.Health.Ratio >= 1; t += Time.deltaTime) yield return null;
            _input.AttackHeld = false;
            float dealt = enemy.Health.Max - enemy.Health.Current;
            Game.Horde.Clear();
            Object.Destroy(dummy);
            yield return Pass(0.8f);
            done(dealt);
        }

        [UnityTest]
        public IEnumerator BiggerSwordReachesFartherAndSharperEdgeHurtsMore()
        {
            yield return Arena();
            AttackStep first = Game.Config.player.combo[0];
            float dealt = -1;
            yield return Swing(null, 0, 1.5f, d => dealt = d);
            Assert.AreEqual(first.damage, dealt, 0.1f);
            yield return Swing(null, 0, first.range + 1.1f, d => dealt = d);
            Assert.AreEqual(0, dealt, "원래는 닿지 않는 거리");
            yield return Swing(UpgradeKind.Reach, 4, first.range + 1.1f, d => dealt = d);
            Assert.AreEqual(first.damage, dealt, 0.1f, "큰 검은 닿고, 피해는 그대로다");
            UpgradeDefinition edge = Game.Config.Upgrade(UpgradeKind.Edge);
            for (int level = 1; level <= edge.MaxLevel; level++)
            {
                yield return Swing(UpgradeKind.Edge, level, 1.5f, d => dealt = d);
                Assert.AreEqual(first.damage * (1 + edge.levels[level - 1].percent / 100), dealt, 0.1f, $"벼린 날 {level}단계");
            }
        }

        [UnityTest]
        public IEnumerator ThirdSwingSendsACrescentPastTheSword()
        {
            yield return Arena();
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Crescent));
            Enemy far = Game.Horde.Spawn(EnemyKind.Obelisk, Game.Player.Position + Vector3.forward * 8.5f);
            yield return Pass(1.1f);
            _input.Aim = Vector3.forward * 5;
            _input.AttackHeld = true;
            yield return Until(() => far.Health.Current < far.Health.Max, 4, "초승달이 먼 적에게 닿음");
            Assert.Greater(Vector3.Distance(far.Position, Game.Player.Position), 4.5f, "검이 닿지 않는 거리");
        }

        [UnityTest]
        public IEnumerator EachKeyCastsItsOwnSpellInTheOrderTheyWereTaken()
        {
            yield return Arena();
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Frost));
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Storm));
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Vortex));
            Assert.AreEqual(3, Game.Run.SpellCount, "네 번째 마법은 얻을 수 없다");
            CollectionAssert.AreEqual(new[] { UpgradeKind.Meteor, UpgradeKind.Frost, UpgradeKind.Storm }, new[] { 0, 1, 2 }.Select(i => Game.Magic.SpellAt(i).Kind));
            foreach (int slot in new[] { 2, 0, 1 })
            {
                _input.Magic = slot;
                yield return Pass(0.3f);
                Assert.IsFalse(Game.Magic.SpellAt(slot).Ready, $"{slot}번 칸");
                if (slot == 2) Assert.IsTrue(Game.Magic.SpellAt(0).Ready && Game.Magic.SpellAt(1).Ready, "누른 마법만 나간다");
            }
            Spell first = Game.Magic.SpellAt(0);
            yield return Until(() => first.Ready, first.Level.cooldown + 1, "다시 쓸 수 있음");
        }

        [UnityTest]
        public IEnumerator SecondDawnBurstsAgainButNeedsMoreLight()
        {
            yield return Arena();
            Enemy enemy = Game.Horde.Spawn(EnemyKind.Obelisk, Game.Player.Position + Vector3.forward * 4);
            yield return Pass(1.1f);
            while (!Game.Player.BurstReady) Game.Player.GainLight(1);
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Echo));
            Assert.IsFalse(Game.Player.BurstReady, "게이지가 더 필요하다");
            while (!Game.Player.BurstReady) Game.Player.GainLight(1);
            int hits = 0;
            float before = enemy.Health.Current;
            _input.Burst = true;
            for (float t = 0; t < 3; t += Time.deltaTime)
            {
                yield return null;
                if (enemy.Health.Current < before) hits++;
                enemy.Health.Refill();
                before = enemy.Health.Current;
            }
            Assert.AreEqual(2, hits);
        }

        [UnityTest]
        public IEnumerator EmberRevivesOnceThenHasToRecharge()
        {
            yield return Arena();
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Phoenix));
            for (int hit = 1; hit <= 3; hit++)
            {
                Assert.IsTrue(Game.Player.TryHurt(Vector3.forward));
                yield return Until(() => !Game.Player.HurtGuarded, 6, "무적 끝");
            }
            Assert.AreEqual(1, Game.Player.Health.Current, "세 번째에는 되살아난다");
            Assert.IsTrue(Game.Player.TryHurt(Vector3.forward));
            Assert.IsFalse(Game.Player.Alive, "다시 켜지기 전에는 쓰러진다");
        }

        [UnityTest]
        public IEnumerator EveryFourthCastGoesOffTwice()
        {
            yield return Arena();
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Overcast));
            Enemy enemy = Game.Horde.Spawn(EnemyKind.Obelisk, Game.Player.Position + Vector3.forward * 5);
            yield return Pass(1.1f);
            _input.Aim = enemy.Position;
            for (int cast = 1; cast <= 4; cast++)
            {
                Game.Magic.SpellAt(0).Refresh();
                _input.Magic = 0;
                int hits = 0;
                for (float t = 0; t < 2; t += Time.deltaTime)
                {
                    yield return null;
                    if (enemy.Health.Ratio < 1) hits++;
                    enemy.Health.Refill();
                }
                Assert.AreEqual(cast == 4 ? 2 : 1, hits, $"{cast}번째 시전");
            }
        }

        [UnityTest]
        public IEnumerator WeakEnemiesAreFinishedButBossesAreNot()
        {
            yield return Arena();
            UpgradeDefinition execute = Game.Config.Upgrade(UpgradeKind.Execute);
            Game.Run.Take(execute);
            foreach (EnemyKind kind in new[] { EnemyKind.Obelisk, EnemyKind.Colossus })
            {
                Enemy enemy = Game.Horde.Spawn(kind, Game.Player.Position + Vector3.forward * 6);
                yield return Pass(1.5f);
                (enemy as BossEnemy)?.Awaken();
                yield return Until(() => enemy.Targetable, 5, "등장");
                float line = execute.levels[0].percent / 100;
                enemy.TakeHit(Hit.Touch(enemy.Health.Max * (1 - line * 1.5f), Vector3.zero));
                Assert.IsFalse(enemy.Health.Dead);
                // 보스는 큰 피해를 받으면 절반에서 한 번 멈춘다.
                while (enemy.Health.Ratio > line && !enemy.Health.Dead)
                {
                    yield return null;
                    if (enemy.Targetable) enemy.TakeHit(Hit.Touch(enemy.Health.Max * line * 0.3f, Vector3.zero));
                }
                Assert.AreEqual(kind == EnemyKind.Obelisk, enemy.Health.Dead, kind.ToString());
                Game.Horde.Clear();
            }
        }

        [UnityTest]
        public IEnumerator ShieldTakesOneHitThenRecharges()
        {
            yield return Arena();
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Shield));
            Game.Magic.OnUpgraded(UpgradeKind.Shield);
            yield return null;
            Assert.IsTrue(Game.Player.TryHurt(Vector3.forward));
            Assert.AreEqual(3, Game.Player.Health.Current);
            yield return Pass(1.5f);
            Assert.IsTrue(Game.Player.TryHurt(Vector3.forward));
            Assert.AreEqual(2, Game.Player.Health.Current);
        }

        [UnityTest]
        public IEnumerator FrostStopsAnEnemyFromAttacking()
        {
            yield return Arena();
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Frost));
            Enemy enemy = Game.Horde.Spawn(EnemyKind.Shade, Game.Player.Position + Vector3.forward * 2);
            yield return Until(() => enemy.Attacking, 10, "공격 준비");
            enemy.Freeze(2);
            Assert.IsFalse(enemy.Attacking);
            Vector3 place = enemy.Position;
            yield return Pass(1.5f);
            Assert.Less(Vector3.Distance(place, enemy.Position), 0.3f);
            Assert.AreEqual(3, Game.Player.Health.Current);
        }
    }
}
