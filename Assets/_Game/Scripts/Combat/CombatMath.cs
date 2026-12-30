using UnityEngine;

namespace Dawn
{
    public static class CombatMath
    {
        /// <summary>부채꼴 안에 원이 걸치는지 검사한다. 높이는 무시한다.</summary>
        public static bool InArc(Vector3 origin, Vector3 direction, float range, float arc, Vector3 target, float radius)
        {
            Vector3 to = target - origin;
            to.y = 0;
            float distance = to.magnitude;
            if (distance > range + radius) return false;
            if (distance <= radius + 0.3f || arc >= 360) return true;
            float spare = Mathf.Asin(Mathf.Clamp01(radius / distance)) * Mathf.Rad2Deg;
            return Vector3.Angle(direction, to) <= arc / 2 + spare;
        }

        public static Vector3 Flat(Vector3 v)
        {
            v.y = 0;
            return v;
        }

        public static Vector3 FlatDirection(Vector3 v, Vector3 fallback)
        {
            v.y = 0;
            return v.sqrMagnitude > 0.0001f ? v.normalized : fallback;
        }

        public static float EaseOut(float t)
        {
            t = 1 - Mathf.Clamp01(t);
            return 1 - t * t * t;
        }

        public static float EaseIn(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }
    }
}
