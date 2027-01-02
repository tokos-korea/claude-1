using UnityEngine;

namespace Dawn.Tests
{
    /// <summary>테스트가 직접 누르는 입력. 누름은 한 프레임만 유지된다.</summary>
    public sealed class ScriptedInput : IGameInput
    {
        public Vector2 Move { get; set; }
        public bool AttackHeld { get; set; }
        public bool AttackPressed => AttackHeld;
        public bool DashPressed { get; private set; }
        public bool BurstPressed { get; private set; }
        public bool ParryPressed { get; private set; }
        public int MagicPressed { get; private set; } = -1;
        public bool PausePressed { get; private set; }
        public bool ConfirmPressed { get; private set; }
        public int ChoicePressed { get; private set; } = -1;

        public bool Dash, Burst, Parry, Pause, Confirm;
        /// <summary>쓸 마법 칸. 0~2.</summary>
        public int Magic = -1;
        public int Choice = -1;
        public Vector3 Aim = Vector3.forward * 5;

        public void Tick(float dt)
        {
            DashPressed = Dash;
            BurstPressed = Burst;
            ParryPressed = Parry;
            MagicPressed = Magic;
            PausePressed = Pause;
            ConfirmPressed = Confirm;
            ChoicePressed = Choice;
            Dash = Burst = Parry = Pause = Confirm = false;
            Choice = Magic = -1;
        }

        public bool TryGetAim(out Vector3 worldPoint)
        {
            worldPoint = Aim;
            return true;
        }
    }
}
