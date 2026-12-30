using UnityEngine;

namespace Dawn
{
    /// <summary>적에게 준 한 번의 타격.</summary>
    public readonly struct Hit
    {
        public readonly float Damage;
        public readonly Vector3 Direction;
        public readonly float Knockback;
        /// <summary>마무리 일격, 새벽빛처럼 방패를 깨고 크게 표시하는 타격.</summary>
        public readonly bool Heavy;
        public readonly bool Magic;
        /// <summary>계속 닿는 약한 마법. 적을 멈칫하게 하지 않고 화면도 멈추지 않는다.</summary>
        public readonly bool Light;

        private Hit(float damage, Vector3 direction, float knockback, bool heavy, bool magic, bool light)
        {
            Damage = damage;
            Direction = direction;
            Knockback = knockback;
            Heavy = heavy;
            Magic = magic;
            Light = light;
        }

        public static Hit Sword(float damage, Vector3 direction, float knockback, bool heavy) => new Hit(damage, direction, knockback, heavy, false, false);
        public static Hit Spell(float damage, Vector3 direction, float knockback, bool heavy = false) => new Hit(damage, direction, knockback, heavy, true, false);
        public static Hit Touch(float damage, Vector3 direction) => new Hit(damage, direction, 1, false, true, true);

        public Hit WithDamage(float damage) => new Hit(damage, Direction, Knockback, Heavy, Magic, Light);
    }
}
