using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace Dawn.Tests
{
    public sealed class FullRunTests : GameFixture
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator BotPlaysFromTitleToEndingAndBackToTitle()
        {
            yield return Load();
            Assert.AreEqual(GameState.Title, Game.Director.State);
            yield return Until(() => Game.Director.Completions == 1, 1500, "처음부터 엔딩까지");
            Assert.Greater(Game.Run.Score, 0);
            Assert.Greater(Game.Run.Kills, 50);
            yield return Until(() => Game.Director.State == GameState.Title, 20, "결과 화면에서 제목으로");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BossReachesPhaseTwoAndDies()
        {
            yield return Load(3, 3);
            yield return Until(() => Game.Enemies.Count > 0, 30, "보스 등장");
            var boss = (BossEnemy)Game.Enemies[0];
            yield return Until(() => boss.PhaseTwo, 300, "보스 2단계");
            yield return Until(() => boss.Health.Dead, 300, "보스 처치");
            yield return Until(() => Game.Director.State == GameState.Results, 60, "결과 화면");
        }
    }
}
