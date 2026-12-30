using System;
using System.Collections.Generic;

namespace Dawn
{
    /// <summary>웨이브의 적을 순서를 섞어 하나씩 내보낸다.</summary>
    public sealed class WaveRunner
    {
        private readonly Queue<EnemyKind> _queue = new Queue<EnemyKind>();
        private readonly int _maxAlive;
        private readonly float _interval;
        private float _timer;

        public int Remaining => _queue.Count;

        public WaveRunner(WaveDefinition wave, Random random)
        {
            _maxAlive = wave.maxAlive;
            _interval = wave.interval;
            var order = new List<EnemyKind>();
            foreach (WaveDefinition.Group group in wave.groups)
                for (int i = 0; i < group.count; i++) order.Add(group.kind);
            for (int i = order.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            foreach (EnemyKind kind in order) _queue.Enqueue(kind);
        }

        public bool TrySpawn(float dt, int alive, out EnemyKind kind)
        {
            kind = default;
            _timer -= dt;
            if (_queue.Count == 0 || alive >= _maxAlive || _timer > 0) return false;
            _timer = _interval;
            kind = _queue.Dequeue();
            return true;
        }

        public bool IsCleared(int alive) => _queue.Count == 0 && alive == 0;
    }
}
