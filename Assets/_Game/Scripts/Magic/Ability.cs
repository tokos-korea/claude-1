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
        /// <summary>매 프레임 갱신해야 하는지. 남이 대신 쓴 효과가 남아 있으면 가지지 않아도 켜 둔다.</summary>
        public virtual bool Running => Owned;
        protected static MagicStats Stats => Game.Config.magic;

        protected Ability(UpgradeKind kind) => Kind = kind;

        public virtual void Tick(float dt) { }
        public virtual void OnHeavySwing(Vector3 origin, Vector3 direction) { }
        public virtual void OnHit(Enemy enemy) { }
        public virtual void OnKill(Enemy enemy) { }
        public virtual void OnDashTick(Vector3 position, bool first) { }
        public virtual void OnDashEnd(Vector3 from, Vector3 to) { }
        /// <summary>세 번째 베기만이 아니라 벨 때마다.</summary>
        public virtual void OnSwing(Vector3 origin, Vector3 direction) { }
        /// <summary>검으로 적의 탄을 벴을 때.</summary>
        public virtual void OnCut(int shots) { }
        public virtual void OnPerfectDodge() { }
        /// <summary>새벽빛이 터졌을 때.</summary>
        public virtual void OnBurst(Vector3 center) { }
        public virtual void OnCast(Spell spell, Vector3 aim) { }
        /// <summary>장면이 바뀌거나 능력이 사라질 때 남은 것을 치운다.</summary>
        public virtual void Clear() { }
    }
}
