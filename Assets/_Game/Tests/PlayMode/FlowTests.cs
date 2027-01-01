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

            foreach (ChatSecret secret in Game.Config.chat.secrets)
            {
                chat.Open();
                foreach (char c in secret.word.ToUpperInvariant()) chat.Type(c);
                chat.Submit();
                yield return null;
                Assert.IsTrue(chat.PictureShown, secret.word);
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

        private static IEnumerator DashNextToAnEnemy(System.Action<Enemy> spawned)
        {
            DevOptions.EmptyWaves = true;
            yield return StartFight();
            Game.Player.Place(Vector3.zero, Vector3.forward);
            Enemy enemy = Game.Horde.Spawn(EnemyKind.Obelisk, Vector3.forward * 4);
            yield return Until(() => enemy.Targetable, 3, "적 등장");
            enemy.Freeze(20);
            spawned(enemy);
            _input.Move = Vector2.right;
            _input.Dash = true;
            yield return null;
            _input.Move = Vector2.zero;
        }

        [UnityTest]
        public IEnumerator PerfectDodgeSetsOffTheDawnWithoutSpendingLight()
        {
            Enemy enemy = null;
            yield return DashNextToAnEnemy(e => enemy = e);
            float light = Game.Player.BurstRatio;
            Assert.IsFalse(Game.Player.TryHurt(Vector3.forward));
            Assert.AreEqual(1, Game.Run.PerfectDodges);
            Assert.AreEqual(1, Game.Player.Health.Ratio);
            Assert.AreEqual(1, enemy.Health.Ratio);
            yield return null;
            Assert.Less(enemy.Health.Ratio, 1, "새벽빛이 바로 터진다");
            Assert.Greater(Game.Player.BurstRatio, light, "게이지는 쓰지 않는다");
            float left = enemy.Health.Ratio;
            Assert.IsFalse(Game.Player.TryHurt(Vector3.forward));
            yield return Pass(2);
            Assert.AreEqual(1, Game.Run.PerfectDodges);
            Assert.AreEqual(left, enemy.Health.Ratio, "회피 한 번에 한 번만");
        }

        [UnityTest]
        public IEnumerator LateDodgeIsSafeButNotPerfect()
        {
            Enemy enemy = null;
            yield return DashNextToAnEnemy(e => enemy = e);
            PlayerStats stats = Game.Config.player;
            float middle = (stats.perfectWindow + stats.dashInvulnerable) / 2;
            for (float t = 0; t < middle - 0.01f; t += Time.deltaTime) yield return null;
            Assert.IsFalse(Game.Player.TryHurt(Vector3.forward));
            yield return Pass(0.3f);
            Assert.AreEqual(0, Game.Run.PerfectDodges);
            Assert.AreEqual(1, Game.Player.Health.Ratio);
            Assert.AreEqual(1, enemy.Health.Ratio);
        }

        private static IEnumerator NextTo(BossEnemy boss, float distance)
        {
            yield return Until(() => boss.TouchHurts, 20, "보스가 땅에 있음");
            Game.Hazards.Clear();
            Game.Projectiles.Clear();
            Game.Telegraphs.Clear();
            Game.Player.Health.Refill();
            Vector3 inward = CombatMath.FlatDirection(-boss.Position, Vector3.back);
            Game.Player.Place(boss.Position + inward * distance, -inward);
        }

        [UnityTest]
        public IEnumerator TouchingABossHurtsOnceThenTwoSecondsAreSafe()
        {
            DevOptions.Upgrades = "Meteor1";
            yield return Load(1, Boss);
            _input = new ScriptedInput();
            Game.Input = _input;
            yield return Pass(1);
            _input.Confirm = true;
            yield return Until(() => Game.Director.State == GameState.Fighting, 40, "보스전 시작");
            var boss = (BossEnemy)Game.Enemies[0];

            yield return NextTo(boss, boss.TouchReach + 1.2f);
            _input.Aim = boss.Position;
            _input.AttackHeld = true;
            for (float t = 0; t < 0.25f; t += Time.deltaTime)
            {
                yield return null;
                Assert.IsFalse(boss.TouchHurts && boss.Touches(Game.Player.Position, Game.Player.HurtRadius), "베다가 저절로 부딪히지 않는다");
            }
            _input.AttackHeld = false;

            yield return Pass(1);
            yield return NextTo(boss, boss.TouchReach + 0.6f);
            int dodges = Game.Run.PerfectDodges;
            Vector3 into = CombatMath.FlatDirection(boss.Position - Game.Player.Position, Vector3.forward);
            _input.Move = new Vector2(into.x, into.z);
            _input.Dash = true;
            yield return Pass(0.1f);
            _input.Move = Vector2.zero;
            Assert.AreEqual(3, Game.Player.Health.Current, "회피로 지나가면 맞지 않는다");
            Assert.AreEqual(dodges, Game.Run.PerfectDodges, "몸을 지나간 것은 완벽한 회피가 아니다");

            // 보스가 그사이 뛰어오를 수 있으므로, 몸 안에 충분히 머문 경우가 나올 때까지 되풀이한다.
            int inside = 0;
            for (int n = 0; n < 12 && inside < 8; n++)
            {
                yield return Pass(1);
                yield return NextTo(boss, 4.4f);
                into = CombatMath.FlatDirection(boss.Position - Game.Player.Position, Vector3.forward);
                _input.Move = new Vector2(into.x, into.z);
                _input.Dash = true;
                yield return null;
                _input.Move = Vector2.zero;
                inside = 0;
                bool was = false;
                for (float t = 0; t < 1; t += Time.deltaTime)
                {
                    Game.Hazards.Clear();
                    Game.Projectiles.Clear();
                    yield return null;
                    bool now = boss.TouchHurts && boss.Touches(Game.Player.Position, Game.Player.HurtRadius);
                    if (was && !now) break;
                    was = now;
                    if (!now) continue;
                    if (!Game.Player.Dodging) inside++;
                    Assert.AreEqual(3, Game.Player.Health.Current, "회피로 들어간 몸 안에서는 맞지 않는다");
                }
            }
            Assert.GreaterOrEqual(inside, 8, "회피가 끝난 뒤에도 몸 안에 있었다");

            yield return Pass(1);
            yield return NextTo(boss, 5);
            yield return null;
            yield return NextTo(boss, 0.3f);
            yield return null;
            yield return null;
            Assert.AreEqual(2, Game.Player.Health.Current, "보스 몸에 닿음");
            for (float t = 0; t < 1.9f; t += Time.deltaTime)
            {
                Assert.IsTrue(Game.Player.HurtGuarded);
                Assert.AreEqual(2, Game.Player.Health.Current, "2초 동안 무적");
                yield return null;
            }
            yield return Until(() => !Game.Player.HurtGuarded || Game.Player.Health.Current < 2, 0.5f, "무적 끝");
        }

        [UnityTest]
        public IEnumerator TouchingAMonsterDoesNotHurt()
        {
            DevOptions.EmptyWaves = true;
            yield return StartFight();
            Game.Player.Place(Vector3.zero, Vector3.forward);
            Enemy enemy = Game.Horde.Spawn(EnemyKind.Brute, Vector3.zero);
            yield return Until(() => enemy.Targetable, 3, "적 등장");
            enemy.Freeze(20);
            yield return Pass(1);
            Assert.AreEqual(3, Game.Player.Health.Current);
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
