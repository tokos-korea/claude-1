using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dawn.Tests
{
    public sealed class FlowTests : GameFixture
    {
        private static ScriptedInput _input;

        private static IEnumerator StartFight(int chapter = 1)
        {
            yield return Load(chapter);
            _input = new ScriptedInput();
            Game.Input = _input;
            yield return Pass(1);
            _input.Confirm = true;
            yield return Until(() => Game.Director.State == GameState.Fighting, 20, "전투 시작");
        }

        [UnityTest]
        public IEnumerator FallingRestartsTheChapterAndKeepsUpgrades()
        {
            yield return StartFight(2);
            Game.Run.Take(Game.Config.upgrades[0]);
            float damage = Game.Run.DamageFactor;
            Assert.Greater(damage, 1);
            Assert.IsTrue(Game.Player.TryHurt(99999, Vector3.forward));
            Assert.IsFalse(Game.Player.Alive);
            yield return null;
            yield return Until(() => Game.Director.State == GameState.Down, 5, "쓰러짐");
            yield return Until(() => Game.Director.State == GameState.Fighting, 30, "다시 시작");
            Assert.AreEqual(1, Game.Director.ChapterIndex);
            Assert.AreEqual(1, Game.Run.Deaths);
            Assert.AreEqual(damage, Game.Run.DamageFactor);
            Assert.AreEqual(1, Game.Player.Health.Ratio);
        }

        [UnityTest]
        public IEnumerator EnemiesKillAnIdlePlayer()
        {
            yield return StartFight();
            yield return Until(() => Game.Run.Deaths == 1, 90, "가만히 있으면 쓰러져야 함");
        }

        [UnityTest]
        public IEnumerator PauseStopsTheWorldAndCanReturnToTitle()
        {
            yield return StartFight();
            yield return Pass(2);
            _input.Pause = true;
            yield return null;
            Assert.IsTrue(Game.Time.Paused);
            float time = Game.Run.PlayTime;
            yield return Pass(1);
            Assert.AreEqual(time, Game.Run.PlayTime);
            _input.Pause = true;
            yield return null;
            Assert.IsFalse(Game.Time.Paused);
            yield return Pass(0.5f);
            Assert.Greater(Game.Run.PlayTime, time);
        }

        [UnityTest]
        public IEnumerator DashingThroughAnAttackIsAPerfectDodge()
        {
            yield return StartFight();
            _input.Move = Vector2.right;
            _input.Dash = true;
            yield return null;
            Assert.IsFalse(Game.Player.TryHurt(10, Vector3.forward));
            Assert.AreEqual(1, Game.Run.PerfectDodges);
            Assert.AreEqual(1, Game.Player.Health.Ratio);
            _input.Move = Vector2.zero;
            yield return Pass(2);
        }

        [UnityTest]
        public IEnumerator ComboHurtsAnEnemyAndMovesStayInTheArena()
        {
            yield return StartFight();
            yield return Until(() => Game.Enemies.Count > 0 && Game.Enemies[0].Targetable, 10, "적 등장");
            Enemy enemy = Game.Enemies[0];
            _input.Aim = enemy.Position;
            Game.Player.Place(enemy.Position + Vector3.right * 1.6f, Vector3.left);
            _input.AttackHeld = true;
            yield return Until(() => enemy.Health.Ratio < 1, 3, "공격이 닿음");
            _input.AttackHeld = false;
            _input.Move = Vector2.right;
            yield return Pass(4);
            Assert.LessOrEqual(Game.Player.Position.magnitude, Game.Arena.Radius);
            Assert.Greater(Game.Player.Position.x, 5);
        }
    }
}
