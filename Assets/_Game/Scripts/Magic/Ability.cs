using UnityEngine;

namespace Dawn
{
    /// <summary>축복으로 얻는 능력 하나. 가지고 있을 때만 호출된다.</summary>
    public abstract class Ability
    {
        public UpgradeKind Kind { get; }
        /// <summary>지금 단계의 수치. 없으면 null.</summary>
        public UpgradeLevel Level => Game.Run.Current(Kind);
        public bool Owned => Level != null;
        protected static MagicStats Stats => Game.Config.magic;

        protected Ability(UpgradeKind kind) => Kind = kind;

        public virtual void Tick(float dt) { }
        public virtual void OnHeavySwing(Vector3 origin, Vector3 direction) { }
        public virtual void OnHit(Enemy enemy) { }
        public virtual void OnKill(Enemy enemy) { }
        public virtual void OnDashTick(Vector3 position, bool first) { }
        public virtual void OnDashEnd(Vector3 from, Vector3 to) { }
        /// <summary>장면이 바뀌거나 능력이 사라질 때 남은 것을 치운다.</summary>
        public virtual void Clear() { }
    }
}
