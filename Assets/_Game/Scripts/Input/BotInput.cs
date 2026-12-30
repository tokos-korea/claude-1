using UnityEngine;

namespace Dawn
{
    /// <summary>자동 검사용 플레이어. 사람과 같은 입력만 쓰고 게임 상태를 바꾸지 않는다.</summary>
    public sealed class BotInput : IGameInput
    {
        private float _dashWait;
        private float _confirmWait;
        private float _orbit = 1;
        private float _orbitTimer;
        private Vector3 _aim;

        public Vector2 Move { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool AttackPressed => AttackHeld;
        public bool DashPressed { get; private set; }
        public bool BurstPressed { get; private set; }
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
            AttackHeld = DashPressed = BurstPressed = ConfirmPressed = false;
            ChoicePressed = -1;
            _dashWait -= dt;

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

            Vector3 danger = Game.Telegraphs.Avoid(me, 1.1f) + Game.Projectiles.Avoid(me, 1.9f);
            _orbitTimer -= dt;
            if (_orbitTimer <= 0)
            {
                _orbitTimer = 1.7f;
                _orbit = -_orbit;
            }

            Vector3 want = -me * 0.1f;
            if (target != null)
            {
                _aim = target.Position;
                Vector3 to = target.Position - me;
                to.y = 0;
                float distance = to.magnitude;
                float reach = Game.Config.player.combo[0].range * 0.72f + target.Radius;
                want = distance > reach ? to / distance : Vector3.Cross(Vector3.up, to / Mathf.Max(distance, 0.01f)) * (_orbit * 0.3f);
                AttackHeld = distance < reach + 1.3f && danger.sqrMagnitude < 0.01f;
                BurstPressed = Game.Player.BurstReady && distance < 6;
            }
            if (danger.sqrMagnitude > 0.01f)
            {
                want = danger.normalized;
                if (_dashWait <= 0 && Game.Telegraphs.Urgent(me, 1.1f))
                {
                    DashPressed = true;
                    _dashWait = 0.5f;
                }
            }
            Move = Vector2.ClampMagnitude(new Vector2(want.x, want.z), 1);
        }
    }
}
