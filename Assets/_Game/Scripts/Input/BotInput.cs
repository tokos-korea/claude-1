using UnityEngine;

namespace Dawn
{
    /// <summary>자동 검사용 플레이어. 화면에 보이는 예고와 사람이 쓰는 입력만 쓰고 게임 상태를 바꾸지 않는다.</summary>
    public sealed class BotInput : IGameInput
    {
        private const int Directions = 16;
        private const float Margin = 0.45f;
        private const float ParryLead = 0.07f;

        private float _dashWait;
        private float _confirmWait;
        private float _castWait;
        private float _orbit = 1;
        private float _orbitTimer;
        private float _noticed;
        private Vector3 _aim;

        public Vector2 Move { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool AttackPressed => AttackHeld;
        public bool DashPressed { get; private set; }
        public bool BurstPressed { get; private set; }
        public bool ParryPressed { get; private set; }
        public int MagicPressed { get; private set; } = -1;
        public bool PausePressed => false;
        public bool ConfirmPressed { get; private set; }
        public int ChoicePressed { get; private set; } = -1;

        public bool TryGetAim(out Vector3 worldPoint)
        {
            worldPoint = _aim;
            return true;
        }

        public void Tick(float dt)
        {
            float raw = TimeDirector.RawDelta;
            Move = Vector2.zero;
            AttackHeld = DashPressed = BurstPressed = ParryPressed = ConfirmPressed = false;
            ChoicePressed = MagicPressed = -1;
            _dashWait -= dt;
            _castWait -= dt;

            if (Game.Director.State != GameState.Fighting)
            {
                _confirmWait -= raw;
                if (_confirmWait > 0) return;
                _confirmWait = 1.4f;
                ConfirmPressed = true;
                ChoicePressed = 0;
                return;
            }
            _confirmWait = 1.4f;
            if (DevOptions.IdleBot) return;

            Vector3 me = Game.Player.Position;
            Enemy target = null;
            float best = float.MaxValue;
            foreach (Enemy enemy in Game.Enemies)
            {
                if (!enemy.Targetable) continue;
                float d = (enemy.Position - me).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                target = enemy;
            }
            _orbitTimer -= dt;
            if (_orbitTimer <= 0)
            {
                _orbitTimer = 1.7f;
                _orbit = -_orbit;
            }

            float danger = Danger(me);
            _noticed = danger > 0 ? _noticed + dt : 0;
            if (_noticed <= DevOptions.BotDelay) danger = 0;
            if (DevOptions.ParryBot && target is BossEnemy)
            {
                danger = 0;
                ParryPressed = Game.Telegraphs.Soonest(me, Game.Player.HurtRadius) < ParryLead;
            }
            Vector3 want = -me * 0.1f;
            if (target != null)
            {
                _aim = target.Position;
                Vector3 to = CombatMath.Flat(target.Position - me);
                float distance = to.magnitude;
                float reach = Game.Run.SwordRange(Game.Config.player.combo[0]) * 0.72f + target.Radius;
                want = distance > reach ? to / distance : Vector3.Cross(Vector3.up, to / Mathf.Max(distance, 0.01f)) * (_orbit * 0.3f);
                AttackHeld = distance < reach + 1.3f && danger <= 0;
                BurstPressed = Game.Player.BurstReady && distance < 6;
                if (_castWait <= 0 && distance < Game.Config.magic.castRange)
                {
                    for (int slot = 0; slot < Game.Config.magic.maxSpells && MagicPressed < 0; slot++)
                        if (Game.Magic.SpellAt(slot)?.Ready == true) MagicPressed = slot;
                    _castWait = 0.6f;
                }
            }
            if (danger > 0) want = Escape(me, want);
            if (_dashWait <= 0 && danger > 0 && (Game.Telegraphs.Urgent(me, Game.Player.HurtRadius) || Game.Projectiles.Urgent(me, Game.Player.HurtRadius)))
            {
                DashPressed = true;
                _dashWait = 0.35f;
            }
            Move = Vector2.ClampMagnitude(new Vector2(want.x, want.z), 1);
        }

        private static float Danger(Vector3 point)
        {
            float danger = Game.Telegraphs.Danger(point, Margin) + Game.Projectiles.Danger(point, Margin);
            foreach (Enemy enemy in Game.Enemies)
                if (enemy is BossEnemy boss && boss.Targetable && boss.Touches(point, Margin)) danger += 1;
            return danger;
        }

        /// <summary>둘러보고 가장 덜 위험한 쪽을 고른다.</summary>
        private static Vector3 Escape(Vector3 me, Vector3 wish)
        {
            Vector3 best = Vector3.zero;
            float bestCost = Danger(me) * 2.5f;
            for (int i = 0; i < Directions; i++)
            {
                float a = i / (float)Directions * Mathf.PI * 2;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                for (int step = 1; step <= 3; step++)
                {
                    float distance = step * 1.3f;
                    Vector3 p = Game.Arena.Resolve(me + d * distance, Game.Player.Radius);
                    float cost = Danger(p) * 2 + distance * 0.35f - Vector3.Dot(d, wish) * 0.25f + (CombatMath.Flat(p - me).magnitude < distance * 0.5f ? 2 : 0);
                    foreach (Enemy enemy in Game.Enemies)
                        if (CombatMath.Flat(enemy.Position - p).magnitude < enemy.Radius + 0.9f) cost += 0.4f;
                    if (cost >= bestCost) continue;
                    bestCost = cost;
                    best = d;
                }
            }
            return best;
        }
    }
}
