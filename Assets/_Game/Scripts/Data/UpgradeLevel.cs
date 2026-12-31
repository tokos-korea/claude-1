using System;
using UnityEngine;

namespace Dawn
{
    /// <summary>능력 한 단계의 수치. 쓰지 않는 값은 0으로 두면 카드에 나오지 않는다.</summary>
    [Serializable]
    public sealed class UpgradeLevel
    {
        [Min(0)] public int count;
        [Min(0)] public float damage;
        [Min(0), Tooltip("m")] public float radius;
        [Min(0), Tooltip("효과가 이어지는 시간 (초)")] public float seconds;
        [Min(0), Tooltip("다시 쓸 수 있을 때까지 (초)")] public float cooldown;
        [Min(0), Tooltip("%")] public float percent;
    }
}
