using UnityEngine;

namespace Dawn
{
    /// <summary>바닥에 표시되는 공격 예고 하나.</summary>
    public sealed class Telegraph
    {
        public GameObject Object;
        public Material Material;
        public AttackShape Shape;
        public float Duration;
        public float Time;
        public bool Active;
        public float Fade;

        public float Left => Duration - Time;
        public void Cancel() => Active = false;
    }
}
