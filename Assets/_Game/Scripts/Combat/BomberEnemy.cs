using UnityEngine;

namespace Dawn
{
    /// <summary>달려와 스스로 터진다. 폭발은 다른 적도 다치게 한다.</summary>
    public sealed class BomberEnemy : Enemy
    {
        private static readonly Color Blast = new Color(1, 0.55f, 0.25f);

        public override bool UsesAttackTurn => false;

        public BomberEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override Vector3 Steer(Vector3 to, float distance) =>
            (CombatMath.FlatDirection(to, Facing) + Separation() * 0.7f + Vector3.Cross(Vector3.up, Facing) * (Mathf.Sin(Clock * 5) * 0.35f)) * Data.moveSpeed;

        protected override void WindupStart()
        {
            Warn(Game.Telegraphs.Circle(Position, Data.attackRadius, WindupTime));
            Game.Audio.Play(Sfx.Fuse, 0.6f, 0.08f);
        }

        protected override void StrikeStart()
        {
            HurtInDanger();
            Explode();
            Health.Damage(Health.Max);
            Die(Vector3.up, false);
        }

        protected override void Die(Vector3 direction, bool quiet)
        {
            // 터지기 전에 쓰러뜨리면 플레이어는 안전하고 옆의 적만 휘말린다.
            if (State != Phase.Strike) Explode();
            base.Die(direction, quiet);
        }

        private void Explode()
        {
            Game.Fx.Slam(Position, Data.attackRadius, Blast, true);
            Game.Audio.Play(Sfx.Slam, 0.7f, 0.12f);
            Game.Magic.Blast(Position, Data.attackRadius, Data.blastDamage, 10, 0.05f);
        }

        protected override void AnimateParts(float dt)
        {
            bool fuse = State == Phase.Windup;
            float charge = fuse ? 1 - Mathf.Clamp01(Timer / WindupTime) : 0;
            float hop = State == Phase.Move ? Mathf.Abs(Mathf.Sin(Clock * 13)) * 0.2f : 0;
            float throb = fuse ? 1 + charge * 0.45f + Mathf.Sin(Clock * (20 + charge * 50)) * 0.08f : 1;
            Model.Body.localPosition = new Vector3(0, 0.48f + hop, 0);
            Model.Body.localRotation = Quaternion.Euler(State == Phase.Stagger ? -24 : 8, 0, Mathf.Sin(Clock * 13) * 9);
            Model.Body.localScale = Vector3.one * throb;
            Model.Head.localRotation = Quaternion.Euler(0, Clock * (fuse ? 700 : 120), 0);
            if (State != Phase.Spawn && State != Phase.Dead && Random.value < dt * (fuse ? 60 : 14))
                Game.Fx.Flame(Position + Vector3.up * (0.95f + hop), 0.4f + charge * 0.6f);
        }
    }
}
