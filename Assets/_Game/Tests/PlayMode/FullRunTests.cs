using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Dawn.Tests
{
    /// <summary>자동 플레이가 섬마다 처음부터 끝까지 가는지 본다. 여섯 개를 이으면 게임 전체다.</summary>
    public sealed class FullRunTests : GameFixture
    {
        /// <summary>끝까지 가는 동안 새 예고가 걸어서 피할 길을 막는 일이 거의 없어야 한다.</summary>
        private static IEnumerator PlayFairly(System.Func<bool> done, float limit, string what)
        {
            var check = new EscapeCheck();
            yield return Until(() =>
            {
                check.Look();
                return done();
            }, limit, what);
            Debug.Log($"[Dawn] 걸어서 피할 길이 막힌 예고: {check.Unfair}/{check.Warnings}");
            Assert.Greater(check.Warnings, 50);
            Assert.Less(check.Unfair, check.Warnings * 0.01f, "예고가 겹쳐 걸어서 피할 길이 없다");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BotClearsTheChapterAndMovesOn([Values(1, 2, 3, 4, 5)] int chapter)
        {
            yield return Load(chapter);
            yield return Until(() => Game.Director.State == GameState.Fighting, 30, "전투 시작");
            Assert.AreEqual(chapter - 1, Game.Director.ChapterIndex);
            yield return PlayFairly(() => Game.Director.ChapterIndex == chapter && Game.Director.State == GameState.Fighting, 1500, "다음 섬으로");
            Assert.AreEqual(3, Game.Player.Health.Current, "섬에 들어올 때 체력이 가득 찬다");
            Debug.Log($"[Dawn] 섬 {chapter}: 전투 {Game.Run.PlayTime:0}초, 처치 {Game.Run.Kills}, 쓰러짐 {Game.Run.Deaths}");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BotFinishesTheLastChapterAndReturnsToTitle()
        {
            yield return Load(6);
            Assert.AreEqual(GameState.Title, Game.Director.State);
            yield return PlayFairly(() => Game.Director.Completions == 1, 2000, "마지막 섬에서 엔딩까지");
            Assert.Greater(Game.Run.Score, 0);
            Assert.Greater(Game.Run.Kills, 50);
            Debug.Log($"[Dawn] 섬 6: 전투 {Game.Run.PlayTime:0}초, 처치 {Game.Run.Kills}, 쓰러짐 {Game.Run.Deaths}");
            yield return Until(() => Game.Director.State == GameState.Title, 20, "결과 화면에서 제목으로");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator FallingToABossRestartsAtTheBoss()
        {
            DevOptions.IdleBot = true;
            yield return Load(2, Boss);
            yield return Until(() => Game.Run.Deaths == 1, 120, "보스에게 쓰러짐");
            yield return Until(() => Game.Director.State == GameState.Fighting && Game.Player.Alive, 40, "다시 시작");
            Assert.AreEqual(1, Game.Director.ChapterIndex);
            Assert.IsInstanceOf<BossEnemy>(Game.Enemies[0]);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator FallingAfterTheMiddleRestartsAtTheMiddle()
        {
            DevOptions.IdleBot = true;
            DevOptions.Upgrades = "Meteor1";
            yield return Load(1, 6);
            yield return Until(() => Game.Run.Deaths == 1, 120, "쓰러짐");
            yield return Until(() => Game.Director.State == GameState.Fighting && Game.Player.Alive, 40, "다시 시작");
            Assert.AreEqual(3, Game.Director.WaveIndex);
            Assert.AreEqual(1, Game.Run.Level(UpgradeKind.Meteor));
        }
    }
}
