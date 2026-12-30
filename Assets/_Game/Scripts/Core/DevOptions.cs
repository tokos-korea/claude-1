using System;
using System.Globalization;

namespace Dawn
{
    /// <summary>
    /// 자동 검사 설정. 빌드에서는 실행 인자로 켠다: -autoplay -chapter 2 -wave 3 -capture 폴더 -capturestep 5 -quitatend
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
        public static float QuitAfter;
        public static string CaptureFolder;
        public static float CaptureStep = 5;
        public static bool QuitAtEnd;

        public static void Reset()
        {
            Autoplay = false;
            StartChapter = StartWave = 0;
            IdleBot = false;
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
                    case "-idlebot": Autoplay = IdleBot = true; break;
                    case "-quitafter": if (float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out float limit)) QuitAfter = limit; break;
                    case "-capture": CaptureFolder = next; break;
                    case "-capturestep": if (float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out float step)) CaptureStep = step; break;
                }
            }
        }
    }
}
