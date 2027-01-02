using System;
using System.Globalization;

namespace Dawn
{
    /// <summary>
    /// 자동 검사 설정. 빌드에서는 실행 인자로 켠다: -autoplay -chapter 2 -wave 3 -upgrades Meteor3,Orbit2 -capture 폴더 -capturestep 5 -quitatend
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DevOptions
    {
        public static bool Autoplay;
        public static int StartChapter;
        /// <summary>시작할 전투 번호 (0부터). 전투 수보다 크면 보스부터.</summary>
        public static int StartWave;
        /// <summary>싸우지 않고 맞기만 한다. 피해와 쓰러짐을 확인할 때 쓴다.</summary>
        public static bool IdleBot;
        /// <summary>자동 플레이가 보스의 공격을 피하지 않고 패링한다.</summary>
        public static bool ParryBot;
        /// <summary>적이 저절로 나오지 않는다. 테스트가 원하는 적만 놓을 때 쓴다.</summary>
        public static bool EmptyWaves;
        /// <summary>시작할 때 가질 능력. 예: Meteor3,Orbit2. 비우면 건너뛴 전투 수만큼 자동으로 고른다.</summary>
        public static string Upgrades;
        /// <summary>화면 속도와 상관없이 1/30초씩 최대한 빨리 돌린다. 길이와 난이도를 잴 때 쓴다.</summary>
        public static bool Fast;
        /// <summary>섬 하나를 끝내면 종료한다.</summary>
        public static bool QuitAtChapterEnd;
        /// <summary>자동 플레이가 예고를 보고 움직이기까지 걸리는 시간 (초). 사람은 0.25~0.4 정도다.</summary>
        public static float BotDelay;
        public static int Seed = 7;
        public static float QuitAfter;
        public static string CaptureFolder;
        public static float CaptureStep = 5;
        public static bool QuitAtEnd;

        public static void Reset()
        {
            Autoplay = false;
            StartChapter = StartWave = 0;
            IdleBot = ParryBot = EmptyWaves = false;
            Upgrades = null;
            Fast = QuitAtChapterEnd = false;
            BotDelay = 0;
            Seed = 7;
            QuitAfter = 0;
            CaptureFolder = null;
            CaptureStep = 5;
            QuitAtEnd = false;
        }

        public static void ReadCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length ? args[i + 1] : "";
                switch (args[i])
                {
                    case "-autoplay": Autoplay = true; break;
                    case "-quitatend": QuitAtEnd = true; break;
                    case "-chapter": if (int.TryParse(next, out int chapter)) StartChapter = Math.Max(0, chapter - 1); break;
                    case "-wave": if (int.TryParse(next, out int wave)) StartWave = Math.Max(0, wave - 1); break;
                    case "-upgrades": Upgrades = next; break;
                    case "-fast": Fast = true; break;
                    case "-quitatchapterend": QuitAtChapterEnd = true; break;
                    case "-seed": if (int.TryParse(next, out int seed)) Seed = seed; break;
                    case "-botdelay": if (float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out float delay)) BotDelay = delay; break;
                    case "-idlebot": Autoplay = IdleBot = true; break;
                    case "-parrybot": Autoplay = ParryBot = true; break;
                    case "-quitafter": if (float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out float limit)) QuitAfter = limit; break;
                    case "-capture": CaptureFolder = next; break;
                    case "-capturestep": if (float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out float step)) CaptureStep = step; break;
                }
            }
        }
    }
}
