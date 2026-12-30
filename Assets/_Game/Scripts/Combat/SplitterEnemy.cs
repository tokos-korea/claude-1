using UnityEngine;

namespace Dawn
{
    /// <summary>뛰어올라 덮친다. 큰 것을 쓰러뜨리면 작은 것 여럿으로 갈라진다.</summary>
    public sealed class SplitterEnemy : Enemy
    {
        private static readonly Color Splash = new Color(0.55f, 1, 0.5f);
        private Vector3 _from;
        private Vector3 _to;

        public SplitterEnemy(EnemyDefinition data, Vector3 position, Transform parent) : base(data, position, parent) { }

        protected override void WindupStart()
        {
            Vector3 to = Vector3.ClampMagnitude(CombatMath.Flat(Game.Player.Position - Position), Data.attackRange);
            _to = Game.Arena.Resolve(Position + to, Data.radius);
            Warn(Game.Telegraphs.Circle(_to, Data.attackRadius, WindupTime + Data.strike));
        }

        protected override void StrikeStart()
        {
            _from = Position;
            Velocity = Vector3.zero;
            Game.Audio.Play(Sfx.EnemySwing, 0.6f, 0.2f);
        }

        protected override void StrikeTick(float dt)
        {
            float t = Mathf.Clamp01(1 - Timer / Data.strike);
            Position = Vector3.Lerp(_from, _to, t);
            Lift = Mathf.Sin(t * Mathf.PI) * 1.9f;
            if (Struck || Timer > 0) return;
            Struck = true;
            Lift = 0;
            HurtInDanger();
            Game.Fx.Slam(_to, Data.attackRadius, Splash);
            Game.Camera.Shake(0.2f);
            Game.Audio.Play(Sfx.Slam, 0.55f, 0.2f);
        }

        protected override void Die(Vector3 direction, bool quiet)
        {
            Lift = 0;
            if (Kind == EnemyKind.Splitter && Game.Director.State == GameState.Fighting)
            {
                int count = Data.Amount(Threat);
                for (int i = 0; i < count; i++)
                {
                    Vector3 side = Quaternion.Euler(0, 360f / count * i + 40, 0) * Vector3.forward;
                    Game.Horde.Spawn(EnemyKind.Splitling, Game.Arena.Resolve(Position + side * 1.3f, 0.5f));
                }
            }
            base.Die(direction, quiet);
        }

        protected override void AnimateParts(float dt)
        {
            float charge = State == Phase.Windup ? CombatMath.EaseOut(1 - Timer / WindupTime) : 0;
            float walk = State == Phase.Move ? Mathf.Sin(Clock * 6) : 0;
            float stretch = State == Phase.Strike ? 0.28f : -charge * 0.38f + walk * 0.1f;
            Model.Body.localScale = Vector3.Lerp(Model.Body.localScale, new Vector3(1 - stretch * 0.6f, 1 + stretch, 1 - stretch * 0.6f), 1 - Mathf.Exp(-20 * dt));
            Model.Body.localRotation = Quaternion.Euler(State == Phase.Stagger ? -18 : 0, 0, walk * 5);
            Model.Head.localPosition = new Vector3(0, 0.55f + Mathf.Sin(Clock * 3.2f) * 0.06f, 0.1f);
        }
    }
}
