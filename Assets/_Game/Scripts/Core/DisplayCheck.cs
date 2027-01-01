#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Dawn
{
    /// <summary>Windows 빌드 전용 -checkdisplay 검사. 키 입력은 게임 내부의 가상 키보드로만 보낸다.</summary>
    internal static class DisplayCheck
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-checkdisplay") < 0) return;
            Game.Director.StartCoroutine(Run());
        }

        private static IEnumerator Run()
        {
            Application.runInBackground = true;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            bool passed = true;
            for (int i = 0; i <= 2; i++)
            {
                yield return new WaitForSecondsRealtime(1.5f);
                var screen = Screen.mainWindowDisplayInfo;
                bool valid = i == 1 ? Screen.fullScreenMode == FullScreenMode.Windowed :
                    Screen.fullScreenMode == FullScreenMode.FullScreenWindow &&
                    Screen.width == screen.width && Screen.height == screen.height;
                Debug.Log($"[DisplayCheck] {i} {Screen.fullScreenMode} {Screen.width}x{Screen.height} display={screen.width}x{screen.height} valid={valid}");
                passed &= valid;
                if (i == 2) break;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F11));
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            }
            InputSystem.RemoveDevice(keyboard);
            Application.Quit(passed ? 0 : 1);
        }
    }
}
#endif
