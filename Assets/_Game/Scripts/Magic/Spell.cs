using UnityEngine;

namespace Dawn
{
    /// <summary>Q, E, R로 쓰는 마법. 얻은 순서대로 칸에 들어간다.</summary>
    public abstract class Spell : Ability
    {
        private float _left;

        public bool Ready => Owned && _left <= 0;
        /// <summary>0이면 막 쓴 상태, 1이면 준비 완료.</summary>
        public float Charge => Owned ? 1 - Mathf.Clamp01(_left / Mathf.Max(0.01f, Level.cooldown)) : 0;
        public float SecondsLeft => Mathf.Max(0, _left);

        protected Spell(UpgradeKind kind) : base(kind) { }

        public void Use(Vector3 aim)
        {
            _left = Level.cooldown;
            Cast(aim);
        }

        /// <summary>재사용 시간과 상관없이 한 번 더 쓴다.</summary>
        public void Repeat(Vector3 aim) => Cast(aim);
        public void Recharge(float seconds) => _left -= seconds;
        public void Refresh() => _left = 0;
        protected abstract void Cast(Vector3 aim);
    }
}
