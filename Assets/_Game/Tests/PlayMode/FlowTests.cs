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
            DevOptions.Upgrades = "Meteor1";
            yield return Load(chapter);
            _input = new ScriptedInput();
            Game.Input = _input;
            yield return Pass(1);
            _input.Confirm = true;
            yield return Until(() => Game.Director.State == GameState.Fighting, 20, "전투 시작");
        }

        [UnityTest]
        public IEnumerator GardenTrapWarnsBeforeStrikingAndPauses()
        {
            DevOptions.EmptyWaves = true;
            yield return StartFight();
            var chapter = Game.Config.chapters[0];
            var socket = Quaternion.Euler(0, 45, 0) * Vector3.forward * (chapter.arenaRadius * 0.36f);
            Game.Player.Place(socket, Vector3.forward);
            var foe = Game.Horde.Spawn(EnemyKind.Brute, -socket);
            foe.Freeze(20);
            yield return Until(() => Game.Telegraphs.Danger(socket, 0) > 0, chapter.trapRecovery, "바닥 예고");
            Assert.AreEqual(1, Game.Player.Health.Ratio);
            _input.Pause = true;
            yield return Pass(chapter.trapWarning + 0.5f);
            Assert.AreEqual(1, Game.Player.Health.Ratio);
            Assert.Greater(Game.Telegraphs.Danger(socket, 0), 0);
            _input.Pause = true;
            yield return Until(() => Game.Player.Health.Ratio < 1, chapter.trapWarning + 1, "가시 발동");
            Assert.AreEqual(0, Game.Telegraphs.Danger(socket, 0));
        }

        [UnityTest]
        public IEnumerator FallingRestartsTheChapterAndKeepsUpgrades()
        {
            yield return StartFight(2);
            Game.Run.Take(Game.Config.Upgrade(UpgradeKind.Orbit));
            for (int hit = 1; hit <= 3; hit++)
            {
                Assert.IsTrue(Game.Player.TryHurt(Vector3.forward), $"{hit}번째 공격");
                Assert.AreEqual(3 - hit, Game.Player.Health.Current);
                if (hit == 3) break;
                Assert.IsTrue(Game.Player.HurtGuarded);
                Assert.IsFalse(Game.Player.TryHurt(Vector3.forward), "맞은 직후에는 무적");
                Assert.AreEqual(3 - hit, Game.Player.Health.Current);
                yield return Until(() => !Game.Player.HurtGuarded, 3, "무적 끝");
            }
            Assert.IsFalse(Game.Player.Alive);
            yield return null;
            yield return Until(() => Game.Director.State == GameState.Down, 5, "쓰러짐");
            yield return Until(() => Game.Director.State == GameState.Fighting, 30, "다시 시작");
            Assert.AreEqual(1, Game.Director.ChapterIndex);
            Assert.AreEqual(1, Game.Run.Deaths);
            Assert.AreEqual(1, Game.Run.Level(UpgradeKind.Orbit));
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
        public IEnumerator ChatStopsTheWorldAndTheSecretWordShowsThePicture()
        {
            yield return StartFight();
            yield return Pass(1);
            ChatBox chat = Game.Ui.Chat;
            chat.Open();
            foreach (char c in "hi") chat.Type(c);
            yield return null;
            Assert.IsTrue(Game.Time.Paused);
            chat.Submit();
            Assert.IsFalse(chat.Busy, "다른 말에는 그림이 뜨지 않는다");

            chat.Open();
            foreach (char c in Game.Config.chat.secretWord) chat.Type(c);
            chat.Submit();
            yield return null;
            Assert.IsTrue(chat.PictureShown);
            Assert.IsTrue(Game.Time.Paused);
            float time = Game.Run.PlayTime;
            yield return Pass(Game.Config.chat.secretTime - 0.5f);
            Assert.IsTrue(chat.PictureShown);
            Assert.AreEqual(time, Game.Run.PlayTime);
            yield return Pass(1);
            Assert.IsFalse(chat.PictureShown);
            Assert.IsFalse(Game.Time.Paused);
            Assert.Greater(Game.Run.PlayTime, time);
        }

        [UnityTest]
        public IEnumerator SoundSlidersChangeTheVolumeOnTheTitle()
        {
            yield return Load();
            float music = Game.Audio.MusicLevel, effects = Game.Audio.SfxLevel;
            try
            {
                yield return Until(() => Game.Ui.Current == Panel.Title, 5, "시작 화면");
                Game.Ui.Sound.Show(true);
                Game.Ui.Sound.Music.value = 3;
                Game.Ui.Sound.Effects.value = 0;
                Assert.AreEqual(0.3f, Game.Audio.MusicLevel, 0.001f);
                Assert.AreEqual(0, Game.Audio.SfxLevel);
                Game.Ui.Show(Panel.None);
                Assert.IsFalse(Game.Ui.Sound.Shown);
            }
            finally
            {
                Game.Audio.MusicLevel = music;
                Game.Audio.SfxLevel = effects;
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator DashingThroughAnAttackIsAPerfectDodge()
        {
            yield return StartFight();
            _input.Move = Vector2.right;
            _input.Dash = true;
            yield return null;
            Assert.IsFalse(Game.Player.TryHurt(Vector3.forward));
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
