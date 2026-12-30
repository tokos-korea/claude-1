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
            Game.Run = new RunState(Game.Config.feel);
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
            // 진짜로 베면 검 피해가 섞이고 맞아서 끊기기도 한다. 같은 횟수의 베기만 알려 줘서 능력의 피해만 잰다.
            bool sword = upgrade.slot == UpgradeSlot.Attack || upgrade.kind == UpgradeKind.Shatter;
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
                    if (++swings % 3 == 0) Game.Magic.OnHeavySwing(Vector3.zero, Vector3.forward);
                    for (int i = 0; i < 5; i++) Game.Magic.OnHit(Game.Enemies[i]);
                }
                if (dash && t >= nextDash)
                {
                    nextDash = t + 0.7f;
                    up = !up;
                    _input.Dash = true;
                    _input.Move = up ? Vector2.up : Vector2.down;
                }
                if (upgrade.slot == UpgradeSlot.Spell || upgrade.slot == UpgradeSlot.Fusion) _input.Magic = true;
                Game.Player.Health.Refill();
                yield return null;
                foreach (Enemy enemy in Game.Enemies)
                {
                    dealt += enemy.Health.Max - enemy.Health.Current;
                    enemy.Health.Refill();
                }
            }
            _input.Move = Vector2.zero;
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
            foreach (UpgradeDefinition upgrade in Game.Config.upgrades.Where(u => u.slot == slot && u.kind != UpgradeKind.Shield))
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
        public IEnumerator PressingMagicCastsOwnedSpellsInTurn()
        {
            yield return Arena();
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Frost));
            Spell first = Game.Magic.Next;
            _input.Magic = true;
            yield return Pass(0.5f);
            Assert.IsFalse(first.Ready);
            Spell second = Game.Magic.Next;
            Assert.IsNotNull(second);
            Assert.AreNotSame(first, second);
            _input.Magic = true;
            yield return Pass(0.5f);
            Assert.IsNull(Game.Magic.Next, "둘 다 썼으면 기다려야 한다");
            yield return Until(() => first.Ready, first.Level.cooldown + 1, "다시 쓸 수 있음");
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
