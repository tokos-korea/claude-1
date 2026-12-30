using UnityEngine;

namespace Dawn
{
    /// <summary>바닥에 표시되는 공격 예고 하나.</summary>
    public sealed class Telegraph
    {
        public GameObject Object;
        public Material Material;
        public bool IsLine;
        public Vector3 Origin;
        public Vector3 Direction;
        public float Radius;
        public float Length;
        public float Duration;
        public float Time;
        public bool Active;
        public float Fade;

        public float Left => Duration - Time;

        public bool Contains(Vector3 point, float radius)
        {
            Vector3 d = point - Origin;
            d.y = 0;
            if (!IsLine) return d.magnitude < Radius + radius;
            float along = Vector3.Dot(d, Direction);
            float side = (d - Direction * along).magnitude;
            return along > -radius && along < Length + radius && side < Radius + radius;
        }

        public void Cancel()
        {
            Active = false;
        }
    }
}
