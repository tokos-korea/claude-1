using System;
using UnityEngine;

namespace Dawn
{
    [Serializable]
    public sealed class AttackStep
    {
        [Min(1)] public float damage = 20;
        [Min(0.1f)] public float range = 3;
        [Range(10, 360)] public float arc = 150;
        [Min(0), Tooltip("초")] public float windup = 0.06f;
        [Min(0.01f), Tooltip("초")] public float swing = 0.12f;
        [Range(0, 1), Tooltip("휘두르는 동안 실제로 맞는 순간 (비율)")] public float hitAt = 0.38f;
        [Min(0), Tooltip("초")] public float recover = 0.12f;
        [Min(0), Tooltip("앞으로 나아가는 속도 (m/s)")] public float lunge = 9;
        [Min(0)] public float knockback = 7;
        [Min(0), Tooltip("맞혔을 때 멈추는 시간 (초)")] public float hitStop = 0.05f;
        [Range(0, 1)] public float shake = 0.25f;
        public bool heavy;
    }
}
