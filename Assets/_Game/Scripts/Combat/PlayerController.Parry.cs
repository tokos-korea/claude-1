using UnityEngine;

namespace Dawn
{
    /// <summary>
    /// 패링. 보스의 공격이 닿기 직전에 눌러 튕겨내면 뒤로 물러나 검격을 날린다.
    /// 막기 → (성공) 뒤로 공중제비 → 칼을 거두는 자세 → 검격. 빗나가면 잠깐 굳어서 마구 누를 수 없다.
    /// </summary>
    public sealed partial class PlayerController
    {
        private static readonly Color Steel = new Color(0.62f, 0.88f, 1);
        private static readonly Vector3 FlipCenter = Vector3.up * 0.9f;

        private readonly CounterSlash _counter;
        private float _parryWindow;
        private float _noBossHint;
        private BossEnemy _parried;
        private Vector3 _backFrom;
        private Vector3 _backTo;
        private int _cut;

        /// <summary>지금 보스의 공격이 닿으면 튕겨낸다.</summary>
        public bool Parrying => _parryWindow > 0;
        /// <summary>패링에 성공해 물러나거나 검격을 날리는 중.</summary>
        public bool Countering => _action == Action.Backstep || _action == Action.Stance || _action == Action.Counter;

        private static bool BossHere()
        {
            foreach (Enemy enemy in Game.Enemies)
                if (enemy is BossEnemy boss && !boss.Health.Dead) return true;
            return false;
        }

        private void StartGuard()
        {
            if (!BossHere())
            {
                if (_noBossHint > 0) return;
                _noBossHint = _stats.parryHintGap;
                Game.Ui.Numbers.Text(Position + Vector3.up * 2.2f, "패링은 보스에게만", Steel, 28);
                return;
            }
            _action = Action.Guard;
            _timer = _stats.parryWindow + _stats.parryMiss;
            _parryWindow = _stats.parryWindow;
            _attackBuffer = _dashBuffer = _magicBuffer = 0;
            _combo.Reset();
            Aim(Vector3.zero, 0);
            Game.Fx.Glint(Position + Vector3.up + Facing * 0.6f, Steel);
            Game.Audio.Play(Sfx.Guard, 0.7f, 0.05f);
        }

        /// <summary>적과 탄을 훑는 도중에 불린다. 피해는 나중에 검격이 닿을 때 준다.</summary>
        private void Deflect(BossEnemy boss)
        {
            FeelSettings feel = Game.Feel;
            _parryWindow = 0;
            _dodgeWindow = 0;
            _parried = boss;
            Vector3 toBoss = CombatMath.FlatDirection(boss.Position - Position, Facing);
            Facing = toBoss;
            _velocity = _knock = Vector3.zero;
            _backFrom = Position;
            _backTo = Retreat(-toBoss);
            _action = Action.Backstep;
            _timer = _stats.parryBackTime;
            _ghostTimer = 0;
            _cut = 0;
            _invulnerable = Mathf.Max(_invulnerable, _stats.parryBackTime + _stats.parryStance + _stats.parryCuts * _stats.parryCutGap + _stats.parryGuard);
            _squash = 0.25f;
            _counter.Clear();

            Game.Run.Parries++;
            GainBurst(_stats.burstPerParry);
            boss.OnParried(_stats.parryStagger);

            Vector3 contact = Position + Vector3.up * 1.05f + toBoss * 0.7f;
            Game.Time.SlowMotion(feel.parrySlowScale, feel.parrySlowTime);
            Game.Time.HitStop(feel.parryHitStop, feel.hitStopScale);
            Game.Camera.Shake(feel.parryShake);
            Game.Camera.Kick(-toBoss, 1.4f);
            Game.Camera.Hold(feel.parryZoom, feel.parryHitStop + feel.parrySlowTime);
            Game.Screen.Pulse(1.5f);
            Game.Screen.Drain(feel.parryDrain, feel.parrySlowTime);
            Game.Ui.Flash(feel.parryFlash);
            Game.Fx.Parry(contact, toBoss);
            Game.Audio.Play(Sfx.Parry, 1, 0.03f);
            Game.Ui.Numbers.Text(Position + Vector3.up * 2.5f - toBoss * 1.5f, "패링!", new Color(1, 0.8f, 0.36f), 58);
        }

        /// <summary>보스 반대쪽으로 물러날 자리. 기둥이나 섬 끝에 막히면 옆으로 비껴간다.</summary>
        private Vector3 Retreat(Vector3 away)
        {
            Vector3 best = Position;
            float bestRoom = -1;
            for (int i = 0; i < 5; i++)
            {
                float turn = (i + 1) / 2 * (i % 2 == 0 ? 40 : -40);
                Vector3 spot = Game.Arena.Resolve(Position + Quaternion.Euler(0, turn, 0) * away * _stats.parryBackDistance, _stats.radius);
                float room = CombatMath.Flat(spot - Position).magnitude - i * 0.3f;
                if (room <= bestRoom) continue;
                bestRoom = room;
                best = spot;
            }
            return best;
        }

        private void TickCounter(float dt)
        {
            if (_parried != null) Facing = CombatMath.FlatDirection(_parried.Position - Position, Facing);
            switch (_action)
            {
                case Action.Backstep:
                    Position = Game.Arena.Resolve(Vector3.Lerp(_backFrom, _backTo, CombatMath.EaseOut(1 - _timer / _stats.parryBackTime)), _stats.radius);
                    _ghostTimer -= dt;
                    if (_ghostTimer <= 0)
                    {
                        _ghostTimer = 0.07f;
                        Game.Fx.Afterimage(_model, new Color(0.12f, 0.32f, 0.75f, 0.5f));
                    }
                    if (_timer > 0) return;
                    _action = Action.Stance;
                    _timer = _stats.parryStance;
                    _squash = 0.35f;
                    Game.Fx.Dash(Position, Facing);
                    Game.Fx.Ring(Position, 3.4f, 0.3f, Steel);
                    Game.Audio.Play(Sfx.Guard, 0.5f, 0.05f);
                    return;
                case Action.Stance:
                    Game.Fx.Gather(Position + Vector3.up * 0.9f, Steel);
                    if (_timer > 0) return;
                    _action = Action.Counter;
                    _timer = 0;
                    return;
                case Action.Counter:
                    if (_timer > 0) return;
                    if (_cut >= _stats.parryCuts)
                    {
                        _action = Action.Free;
                        _parried = null;
                        return;
                    }
                    Slice();
                    return;
            }
        }

        private void Slice()
        {
            bool last = _cut == _stats.parryCuts - 1;
            bool mirrored = _cut % 2 == 1;
            _timer += _stats.parryCutGap;
            _squash = last ? 0.3f : 0.14f;
            _swingAngle = mirrored ? 130 : -130;
            Game.Fx.Swing(Position + Vector3.up * 0.95f, Facing, last ? 320 : 220, last ? 4.4f : 3.4f, mirrored, last ? 0.34f : 0.24f,
                new Color(0.7f, 1.7f, 3.4f), new Color(4.5f, 5.6f, 7), last ? 0 : mirrored ? -24 : 24);
            Game.Projectiles.Cut(Position, Facing, _stats.parryCutRange, 200);
            _counter.Launch(_parried, Position + Vector3.up * 0.95f, _cut, last);
            Game.Camera.Kick(Facing, last ? 1.2f : 0.5f);
            Game.Camera.Shake(last ? 0.35f : 0.18f);
            Game.Audio.Play(last ? Sfx.SwingHeavy : Sfx.Swing, 1, 0.06f);
            Game.Audio.Play(Sfx.Crescent, 0.9f, 0.08f);
            _cut++;
        }

        /// <summary>공중제비는 발이 아니라 몸 가운데를 축으로 돈다.</summary>
        private void Flip(Transform root)
        {
            float t = Mathf.Clamp01(1 - _timer / _stats.parryBackTime);
            Quaternion turn = Quaternion.LookRotation(Facing) * Quaternion.Euler(-360 * Mathf.SmoothStep(0, 1, t), 0, 0);
            root.rotation = turn;
            root.position = Position + Vector3.up * (4 * t * (1 - t) * _stats.parryHop) + FlipCenter - turn * FlipCenter;
        }
    }
}
