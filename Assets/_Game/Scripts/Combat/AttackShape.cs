using UnityEngine;

namespace Dawn
{
    public enum ShapeKind { Circle, Line, Ring }

    /// <summary>공격이 닿는 자리. 예고 그림과 실제 판정이 같은 값을 쓰므로 그림 밖에서는 맞지 않는다.</summary>
    public readonly struct AttackShape
    {
        public readonly ShapeKind Kind;
        public readonly Vector3 Origin;
        public readonly Vector3 Direction;
        /// <summary>원과 고리의 바깥 반지름, 직선 폭의 절반.</summary>
        public readonly float Radius;
        public readonly float Inner;
        public readonly float Length;

        private AttackShape(ShapeKind kind, Vector3 origin, Vector3 direction, float radius, float inner, float length)
        {
            Kind = kind;
            Origin = origin;
            Direction = direction;
            Radius = radius;
            Inner = inner;
            Length = length;
        }

        public static AttackShape Circle(Vector3 center, float radius) => new AttackShape(ShapeKind.Circle, center, Vector3.forward, radius, 0, 0);
        public static AttackShape Ring(Vector3 center, float inner, float outer) => new AttackShape(ShapeKind.Ring, center, Vector3.forward, outer, inner, 0);
        public static AttackShape Line(Vector3 origin, Vector3 direction, float length, float halfWidth) => new AttackShape(ShapeKind.Line, origin, direction, halfWidth, 0, length);

        public bool Contains(Vector3 point, float margin)
        {
            Vector3 d = point - Origin;
            d.y = 0;
            if (Kind == ShapeKind.Line)
            {
                float along = Vector3.Dot(d, Direction);
                float side = (d - Direction * along).magnitude;
                return along > -margin && along < Length + margin && side < Radius + margin;
            }
            float distance = d.magnitude;
            return distance < Radius + margin && (Kind == ShapeKind.Circle || distance > Inner - margin);
        }

        /// <summary>가운데에서 가장 가까운 바깥까지 걸어야 하는 거리.</summary>
        public float EscapeDistance => Kind == ShapeKind.Ring ? (Radius - Inner) / 2 : Radius;
    }
}
