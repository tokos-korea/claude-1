using UnityEngine;

namespace Dawn
{
    public interface IGameInput
    {
        Vector2 Move { get; }
        /// <summary>월드 좌표 조준점. 포인터가 없으면(패드) false.</summary>
        bool TryGetAim(out Vector3 worldPoint);
        bool AttackHeld { get; }
        bool AttackPressed { get; }
        bool DashPressed { get; }
        bool BurstPressed { get; }
        /// <summary>패링. 보스의 공격만 튕겨낼 수 있다.</summary>
        bool ParryPressed { get; }
        /// <summary>쓰려는 마법 칸. 0~2 (Q, E, R), 누르지 않았으면 -1.</summary>
        int MagicPressed { get; }
        bool PausePressed { get; }
        bool ConfirmPressed { get; }
        /// <summary>0~2, 선택하지 않았으면 -1.</summary>
        int ChoicePressed { get; }
        void Tick(float dt);
    }
}
