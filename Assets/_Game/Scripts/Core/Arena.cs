using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>원형 전투장. 물리 엔진 없이 원끼리만 밀어낸다.</summary>
    public sealed class Arena
    {
        public readonly struct Obstacle
        {
            public readonly Vector3 Position;
            public readonly float Radius;
            public Obstacle(Vector3 position, float radius)
            {
                Position = position;
                Radius = radius;
            }
        }

        private static readonly int FloorId = Shader.PropertyToID("_DawnFloorRadius");
        private readonly List<Obstacle> _obstacles = new List<Obstacle>();

        public float Radius { get; private set; } = 14;
        public IReadOnlyList<Obstacle> Obstacles => _obstacles;

        public void Reset(float radius)
        {
            Radius = radius;
            Shader.SetGlobalFloat(FloorId, radius);
            _obstacles.Clear();
        }

        public void AddObstacle(Vector3 position, float radius) => _obstacles.Add(new Obstacle(position, radius));

        public Vector3 Resolve(Vector3 position, float radius)
        {
            position.y = 0;
            for (int i = 0; i < _obstacles.Count; i++)
            {
                Obstacle obstacle = _obstacles[i];
                Vector3 away = position - obstacle.Position;
                away.y = 0;
                float min = obstacle.Radius + radius;
                float distance = away.magnitude;
                if (distance >= min) continue;
                position = obstacle.Position + (distance > 0.001f ? away / distance : Vector3.forward) * min;
                position.y = 0;
            }
            return Vector3.ClampMagnitude(position, Mathf.Max(0, Radius - radius));
        }

        public bool Hits(Vector3 position, float radius)
        {
            for (int i = 0; i < _obstacles.Count; i++)
            {
                Vector3 d = position - _obstacles[i].Position;
                d.y = 0;
                float min = _obstacles[i].Radius + radius;
                if (d.sqrMagnitude < min * min) return true;
            }
            return false;
        }

        public Vector3 SpawnPoint(System.Random random, Vector3 awayFrom, float minDistance)
        {
            Vector3 best = Vector3.zero;
            float bestDistance = -1;
            for (int i = 0; i < 12; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2;
                float r = Mathf.Lerp(0.45f, 0.88f, (float)random.NextDouble()) * Radius;
                Vector3 p = Resolve(new Vector3(Mathf.Cos(angle) * r, 0, Mathf.Sin(angle) * r), 1);
                float d = Vector3.Distance(p, awayFrom);
                if (d >= minDistance) return p;
                if (d <= bestDistance) continue;
                bestDistance = d;
                best = p;
            }
            return best;
        }
    }
}
