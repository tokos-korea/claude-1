using System;
using UnityEngine;

namespace Dawn
{
    [Serializable]
    public sealed class WaveDefinition
    {
        [Serializable]
        public sealed class Group
        {
            public EnemyKind kind;
            [Min(1)] public int count = 3;
        }

        public Group[] groups = Array.Empty<Group>();
        [Min(1), Tooltip("동시에 나와 있을 수 있는 적 수")] public int maxAlive = 6;
        [Min(0.05f), Tooltip("등장 간격 (초)")] public float interval = 0.4f;

        public int TotalCount
        {
            get
            {
                int total = 0;
                foreach (Group group in groups) total += group.count;
                return total;
            }
        }
    }
}
