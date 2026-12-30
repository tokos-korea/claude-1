using UnityEngine;

namespace Dawn
{
    public sealed class Health
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool Dead => Current <= 0;
        public float Ratio => Current / Max;

        public Health(float max)
        {
            Max = Mathf.Max(1, max);
            Current = Max;
        }

        public float Damage(float amount)
        {
            float dealt = Mathf.Clamp(amount, 0, Current);
            Current -= dealt;
            return dealt;
        }

        public void Heal(float amount)
        {
            if (Dead) return;
            Current = Mathf.Min(Max, Current + Mathf.Max(0, amount));
        }

        public void Refill() => Current = Max;

        public void RaiseMax(float amount)
        {
            Max += Mathf.Max(0, amount);
            Current = Mathf.Min(Max, Current + Mathf.Max(0, amount));
        }
    }
}
