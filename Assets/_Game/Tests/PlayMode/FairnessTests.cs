using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dawn.Tests
{
    /// <summary>가만히 서 있는 플레이어를 때리는 모든 공격이, 맞기 전에 그 자리를 충분히 예고했는지 잰다.</summary>
    public sealed class FairnessTests : GameFixture
    {
        private const float Needed = 0.35f;
        private const float Memory = 3;
        private readonly Queue<float> _warnings = new Queue<float>();
        private float _clock;

        private IEnumerator Watch(float seconds, string who, System.Action everyFrame = null)
        {
            int hits = 0;
            float end = _clock + seconds;
            while (_clock < end)
            {
                yield return null;
                float dt = Time.deltaTime;
                _clock += Mathf.Max(dt, 0.001f);
                PlayerController player = Game.Player;
                while (_warnings.Count > 0 && _warnings.Peek() < _clock - Memory) _warnings.Dequeue();
                if (Game.Telegraphs.Danger(player.Position, player.HurtRadius) > 0)
                    for (float t = 0; t < dt; t += 0.005f) _warnings.Enqueue(_clock);
                if (player.Health.Current < 3)
                {
                    hits++;
                    Assert.GreaterOrEqual(_warnings.Count * 0.005f, Needed, $"{who}: 예고 없이 맞음 ({hits}번째)");
                    player.Health.Refill();
                    _warnings.Clear();
                }
                everyFrame?.Invoke();
            }
            Assert.Greater(hits, 0, $"{who}: 가만히 있어도 맞지 않는다");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator MonstersAlwaysWarnFirst([Values(1, 5)] int chapter)
        {
            DevOptions.IdleBot = DevOptions.EmptyWaves = true;
            DevOptions.Upgrades = "Meteor1";
            yield return Load(chapter);
            yield return Until(() => Game.Director.State == GameState.Fighting, 30, "전투 시작");
            foreach (EnemyDefinition enemy in Game.Config.enemies)
            {
                if (Game.Config.IsBoss(enemy.kind)) continue;
                Game.Horde.Clear();
                Game.Hazards.Clear();
                Game.Projectiles.Clear();
                Game.Telegraphs.Clear();
                _warnings.Clear();
                Game.Player.Place(new Vector3(0, 0, -2), Vector3.forward);
                EnemyKind kind = enemy.kind;
                yield return Watch(14, $"{enemy.displayName} (위험도 {Game.Director.Threat})", () =>
                {
                    if (Game.Enemies.Count == 0) Game.Horde.Spawn(kind, new Vector3(1, 0, 4));
                });
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BossesAlwaysWarnFirst([Values(2, 4, 6)] int chapter)
        {
            DevOptions.IdleBot = true;
            DevOptions.Upgrades = "Meteor1";
            yield return Load(chapter, Boss);
            yield return Until(() => Game.Director.State == GameState.Fighting, 40, "보스전 시작");
            var boss = (BossEnemy)Game.Enemies[0];
            yield return Watch(45, boss.Name + " 1단계");
            boss.TakeHit(Hit.Spell(boss.Health.Max * 0.6f, Vector3.forward, 0));
            Assert.IsTrue(boss.PhaseTwo);
            yield return Watch(75, boss.Name + " 2단계");
        }
    }
}
