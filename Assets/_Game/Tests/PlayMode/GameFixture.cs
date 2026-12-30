using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Dawn.Tests
{
    /// <summary>실제 게임 씬을 고정 간격으로 빠르게 돌린다.</summary>
    public abstract class GameFixture
    {
        private const float Step = 1f / 30;
        /// <summary>전투 수보다 큰 번호를 주면 보스부터 시작한다.</summary>
        protected const int Boss = 99;
        private int _vSync;
        private float _volume;

        [SetUp]
        public void Prepare()
        {
            _vSync = QualitySettings.vSyncCount;
            _volume = AudioListener.volume;
            QualitySettings.vSyncCount = 0;
            AudioListener.volume = 0;
            Time.captureDeltaTime = Step;
            DevOptions.Reset();
            DevOptions.Autoplay = true;
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Scene game = SceneManager.GetSceneByName("Dawn");
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty" + Time.frameCount));
            if (game.isLoaded) yield return SceneManager.UnloadSceneAsync(game);
            DevOptions.Reset();
            Time.captureDeltaTime = 0;
            Time.timeScale = 1;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = _vSync;
            AudioListener.volume = _volume;
        }

        protected static IEnumerator Load(int chapter = 1, int wave = 1)
        {
            DevOptions.StartChapter = chapter - 1;
            DevOptions.StartWave = wave - 1;
            SceneManager.LoadScene("Dawn");
            yield return null;
            yield return null;
        }

        /// <param name="limit">게임 속 시간 제한 (초). 넘으면 막힌 것으로 본다.</param>
        protected static IEnumerator Until(Func<bool> done, float limit, string what)
        {
            float left = limit;
            while (!done())
            {
                left -= Step;
                if (left <= 0)
                    Assert.Fail($"{limit}초 안에 끝나지 않음: {what} (상태 {Game.Director.State}, {Game.Director.ChapterIndex + 1}장 {Game.Director.WaveIndex + 1}번째 전투, 적 {Game.Enemies.Count}, 체력 {Game.Player.Health.Current})");
                yield return null;
            }
        }

        protected static IEnumerator Pass(float seconds)
        {
            for (float t = 0; t < seconds; t += Step) yield return null;
        }
    }
}
