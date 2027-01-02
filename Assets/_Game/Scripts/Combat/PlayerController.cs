using UnityEngine;

namespace Dawn
{
    public sealed partial class PlayerController
    {
        private enum Action { Free, Windup, Swing, Recover, Dash, Cast, BurstCharge, BurstRecover, Guard, Backstep, Stance, Counter, Down }

        private static readonly Color Gold = new Color(1, 0.77f, 0.42f);

        private readonly PlayerStats _stats;
        private readonly CharacterModel _model;
        private readonly Ribbon _scarfA;
        private readonly Ribbon _scarfB;
        private readonly ComboTracker _combo;
        private readonly Light _light;

        private Action _action;
        private float _timer;
        private Vector3 _velocity;
        private Vector3 _knock;
        private Vector3 _dashDirection;
        private float _invulnerable;
        private float _dodgeWindow;
        private float _dodgeLeft;
        private float _attackBuffer;
        private float _dashBuffer;
        private float _magicBuffer;
        private int _magicSlot;
        private float _swingTime = 0.1f;
        private float _hurtGuard;
        private Vector3 _dashFrom;
        private float _dashEnergy;
        private float _ghostTimer;
        private float _gatherTimer;
        private float _stride;
        private float _flash;
        private float _swingAngle = 55;
        private float _bodyTwist;
        private float _squash;
        private bool _perfectUsed;
        private bool _freeBurst;
        private bool _landed;
        private int _step;
        private float _burst;

        public Health Health { get; }
        public Vector3 Position { get; private set; }
        public Vector3 Facing { get; private set; } = Vector3.forward;
        public float Radius => _stats.radius;
        public float HurtRadius => _stats.hurtRadius;
        /// <summary>방금 맞아서 잠깐 무적인 상태.</summary>
        public bool HurtGuarded => _hurtGuard > 0;
        /// <summary>회피로 무적인 동안.</summary>
        public bool Dodging => _dodgeLeft > 0;
        public bool Alive => !Health.Dead;
        private float BurstMax => _stats.burstMax * (1 + (Game.Run.Current(UpgradeKind.Echo)?.percent ?? 0) / 100);
        public float BurstRatio => Mathf.Clamp01(_burst / BurstMax);
        public bool BurstReady => _burst >= BurstMax;
        public int MaxDashes => _stats.dashCharges + (Game.Run.Current(UpgradeKind.Gale)?.count ?? 0);
        public float DashEnergy => _dashEnergy;
        /// <summary>연출 중에는 입력을 받지 않는다.</summary>
        public bool Controllable { get; set; }
        public CharacterModel Model => _model;

        public PlayerController(GameConfig config, Transform parent)
        {
            _stats = config.player;
            Health = new Health(_stats.hearts);
            _combo = new ComboTracker(_stats.combo.Length, _stats.comboWindow);
            _model = ModelFactory.Warden(parent, config.toon);
            var root = new Color(1, 0.62f, 0.25f, 0.22f);
            var tip = new Color(1, 0.36f, 0.2f, 0.5f);
            _scarfA = new Ribbon(_model.Body, new Vector3(-0.1f, 0.96f, -0.2f), 11, 1.75f, 0.27f, root, tip, _model.Material);
            _counter = new CounterSlash(_stats, config.slash, parent);
            _light = new GameObject("WardenLight").AddComponent<Light>();
            _light.transform.SetParent(_model.Root, false);
            _light.transform.localPosition = new Vector3(0, config.feel.playerLightHeight, 0.5f);
            _light.type = LightType.Point;
            _light.color = config.feel.playerLightColor;
            _light.range = config.feel.playerLightRange;
            _light.intensity = config.feel.playerLight;
            _light.shadows = LightShadows.None;
            _scarfB = new Ribbon(_model.Body, new Vector3(0.12f, 0.94f, -0.2f), 9, 1.3f, 0.2f, root, tip, _model.Material);
        }

        public void Place(Vector3 position, Vector3 facing)
        {
            Position = position;
            Facing = facing;
            _velocity = _knock = Vector3.zero;
            _action = Action.Free;
            _dashEnergy = MaxDashes;
            _invulnerable = _dodgeWindow = _dodgeLeft = 0;
            _hurtGuard = 0;
            _freeBurst = false;
            _parryWindow = 0;
            _parried = null;
            _counter.Clear();
            _attackBuffer = _dashBuffer = _magicBuffer = 0;
            _combo.Reset();
            _model.SetDissolve(0);
            Animate(0.016f);
            _scarfA.Snap();
            _scarfB.Snap();
        }

        public void ResetForNewRun()
        {
            _burst = 0;
            Health.Refill();
        }

        /// <summary>적을 쓰러뜨리면 새벽빛 게이지가 바로 찬다.</summary>
        public void GainLight(int light) => GainBurst(light * _stats.burstPerLight);

        private void GainBurst(float amount)
        {
            bool before = BurstReady;
            _burst = Mathf.Min(BurstMax, _burst + amount);
            if (before || !BurstReady) return;
            Game.Audio.Play(Sfx.Ready);
            Game.Fx.Ring(Position, 5, 0.5f, Gold);
        }

        public void Tick(float dt)
        {
            _invulnerable -= dt;
            _dodgeWindow -= dt;
            _dodgeLeft -= dt;
            _attackBuffer -= dt;
            _dashBuffer -= dt;
            _magicBuffer -= dt;
            _hurtGuard -= dt;
            _parryWindow -= dt;
            _noBossHint -= dt;
            _counter.Tick(dt);
            _flash = Mathf.MoveTowards(_flash, 0, dt * 6);
            _squash = Mathf.Lerp(_squash, 0, 1 - Mathf.Exp(-12 * dt));
            _dashEnergy = Mathf.Min(MaxDashes, _dashEnergy + dt / _stats.dashRecharge);
            if (_freeBurst)
            {
                _freeBurst = false;
                _invulnerable = Mathf.Max(_invulnerable, _stats.burstRecover);
                Unleash();
            }

            Vector3 move = Vector3.zero;
            bool attack = false;
            if (Controllable && Alive)
            {
                IGameInput input = Game.Input;
                move = new Vector3(input.Move.x, 0, input.Move.y);
                if (input.AttackPressed) _attackBuffer = _stats.inputBuffer;
                if (input.DashPressed) _dashBuffer = _stats.inputBuffer;
                if (input.MagicPressed >= 0)
                {
                    _magicBuffer = _stats.inputBuffer;
                    _magicSlot = input.MagicPressed;
                    if (Game.Magic.SpellAt(_magicSlot)?.Ready != true) Game.Ui.Hud.OnSpellDenied(_magicSlot);
                }
                attack = input.AttackHeld || _attackBuffer > 0;
                bool busy = _action == Action.Dash || _action == Action.BurstCharge || _action == Action.Guard || Countering;
                if (input.ParryPressed && !busy) StartGuard();
                else if (_dashBuffer > 0 && (_dashEnergy >= 1 || Game.Magic.Noon.Active) && !busy) StartDash(move);
                else if (input.BurstPressed && BurstReady && !busy) StartBurst();
                else if (_magicBuffer > 0 && !busy && _action != Action.Swing) StartCast();
            }

            _timer -= dt;
            float control = 1;
            switch (_action)
            {
                case Action.Free:
                    _combo.TickIdle(dt);
                    if (attack) StartAttack(move);
                    break;
                case Action.Windup:
                    control = _stats.attackMoveFactor;
                    if (_timer <= 0) Strike();
                    break;
                case Action.Swing:
                    control = 0;
                    if (!_landed && _timer <= _swingTime * (1 - _stats.combo[_step].hitAt)) Land();
                    if (_timer <= 0)
                    {
                        _action = Action.Recover;
                        _timer = _stats.combo[_step].recover / Game.Magic.Noon.Speed;
                    }
                    break;
                case Action.Recover:
                    control = _stats.attackMoveFactor * 1.6f;
                    if (_timer <= 0)
                    {
                        _action = Action.Free;
                        if (attack) StartAttack(move);
                    }
                    break;
                case Action.Dash:
                    TickDash(dt);
                    control = 0;
                    break;
                case Action.Cast:
                    control = _stats.attackMoveFactor * 2;
                    if (_timer <= 0) _action = Action.Free;
                    break;
                case Action.BurstCharge:
                    control = 0;
                    _gatherTimer -= dt;
                    if (_gatherTimer <= 0)
                    {
                        _gatherTimer = 0.012f;
                        Game.Fx.Gather(Position + Vector3.up * 0.9f, Gold);
                    }
                    if (_timer <= 0) ReleaseBurst();
                    break;
                case Action.BurstRecover:
                    control = 0.3f;
                    if (_timer <= 0) _action = Action.Free;
                    break;
                case Action.Guard:
                    control = 0;
                    if (_timer <= 0) _action = Action.Free;
                    break;
                case Action.Backstep:
                case Action.Stance:
                case Action.Counter:
                    control = 0;
                    TickCounter(dt);
                    break;
                case Action.Down:
                    control = 0;
                    break;
            }

            if (_action != Action.Dash)
            {
                Vector3 goal = move * (_stats.moveSpeed * control);
                _velocity = Vector3.MoveTowards(_velocity, goal, _stats.acceleration * dt);
                if (_action == Action.Free && move.sqrMagnitude > 0.02f)
                    Facing = Vector3.Slerp(Facing, move.normalized, 1 - Mathf.Exp(-_stats.turnSpeed * dt)).normalized;
            }
            if (_action == Action.Swing) BrakeBeforeBoss();
            _knock = Vector3.Lerp(_knock, Vector3.zero, 1 - Mathf.Exp(-9 * dt));
            Position = Game.Arena.Resolve(Position + (_velocity + _knock) * dt, _stats.radius);
            Animate(dt);
        }

        private void StartAttack(Vector3 move)
        {
            _attackBuffer = 0;
            _step = _combo.Begin();
            AttackStep step = _stats.combo[_step];
            Aim(move, Game.Run.SwordRange(step));
            _action = Action.Windup;
            _timer = step.windup / Game.Magic.Noon.Speed;
        }

        private void Aim(Vector3 move, float range)
        {
            Vector3 wish = Facing;
            if (Game.Input.TryGetAim(out Vector3 point)) wish = CombatMath.FlatDirection(point - Position, Facing);
            else if (move.sqrMagnitude > 0.05f) wish = move.normalized;

            Enemy best = null;
            float bestScore = float.MaxValue;
            float reach = Mathf.Max(_stats.aimAssistRange, range);
            foreach (Enemy enemy in Game.Enemies)
            {
                if (!enemy.Targetable) continue;
                Vector3 to = CombatMath.Flat(enemy.Position - Position);
                float distance = to.magnitude - enemy.Radius;
                float angle = Vector3.Angle(wish, to);
                if (distance > reach || angle > _stats.aimAssistAngle) continue;
                float score = distance + angle * 0.05f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = enemy;
            }
            Facing = best != null ? CombatMath.FlatDirection(best.Position - Position, wish) : wish;
        }

        private void Strike()
        {
            AttackStep step = _stats.combo[_step];
            float range = Game.Run.SwordRange(step);
            _action = Action.Swing;
            _timer = _swingTime = step.swing / Game.Magic.Noon.Speed;
            _velocity = Facing * step.lunge;
            _squash = step.heavy ? 0.3f : 0.16f;

            Color color = Game.Magic.Noon.Active ? new Color(4.2f, 2.9f, 1.1f) : step.heavy ? new Color(3.4f, 1.35f, 0.4f) : new Color(3, 1.35f, 0.45f);
            Game.Fx.Swing(Position + Vector3.up * 0.85f, Facing, Mathf.Min(Game.Run.SwordArc(step) + 20, 359), range * 1.06f, _step % 2 == 1, (step.heavy ? 0.36f : 0.27f) * Mathf.Sqrt(Game.Run.SwordDamage(step) / step.damage), color, new Color(6, 4.4f, 2.4f), _step == 0 ? 7 : _step == 1 ? -9 : 0);
            Game.Audio.Play(step.heavy ? Sfx.SwingHeavy : Sfx.Swing, 0.8f, 0.09f);
            _landed = false;
            Game.Magic.OnSwing(Position, Facing, step.heavy);
        }

        /// <summary>궤적이 적 위를 지나는 순간에 맞춰 판정한다. 그래야 타격 정지 화면에 칼이 닿아 보인다.</summary>
        private void Land()
        {
            _landed = true;
            AttackStep step = _stats.combo[_step];
            float range = Game.Run.SwordRange(step), arc = Game.Run.SwordArc(step), damage = Game.Run.SwordDamage(step);

            int hits = 0;
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                if (!enemy.Targetable || !CombatMath.InArc(Position, Facing, range, arc, enemy.Position, enemy.Radius)) continue;
                Vector3 direction = CombatMath.FlatDirection(enemy.Position - Position, Facing);
                if (enemy.TakeHit(Hit.Sword(damage, direction, step.knockback, step.heavy)))
                {
                    GainBurst(_stats.burstPerHit);
                    Game.Magic.OnHit(enemy);
                }
                hits++;
            }
            int cut = Game.Projectiles.Cut(Position, Facing, range, arc);
            if (cut > 0) Game.Magic.OnCut(cut);
            if (hits > 0) Game.Director.OnPlayerHit(step.heavy);
            if (hits + cut > 0)
            {
                Game.Time.HitStop(step.hitStop, Game.Feel.hitStopScale);
                Game.Camera.Shake(step.shake);
                Game.Camera.Kick(Facing, step.heavy ? 1.5f : 0.7f);
                if (step.heavy)
                {
                    Game.Camera.Punch(1);
                    Game.Screen.Pulse(0.8f);
                }
                Game.Audio.Play(step.heavy ? Sfx.HitHeavy : Sfx.Hit, 1, 0.1f);
            }
        }

        /// <summary>베면서 나가는 힘으로 보스 몸에 부딪히지 않을 만큼만 빠르게 한다.</summary>
        private void BrakeBeforeBoss()
        {
            foreach (Enemy enemy in Game.Enemies)
            {
                if (!(enemy is BossEnemy boss) || !boss.Targetable) continue;
                Vector3 to = CombatMath.Flat(boss.Position - Position);
                if (Vector3.Dot(to, _velocity) <= 0) continue;
                float room = Mathf.Max(0, to.magnitude - boss.TouchReach - _stats.lungeGap);
                _velocity = Vector3.ClampMagnitude(_velocity, Mathf.Sqrt(2 * _stats.acceleration * room));
            }
        }

        private void StartDash(Vector3 move)
        {
            _dashBuffer = 0;
            if (!Game.Magic.Noon.Active) _dashEnergy -= 1;
            _dashFrom = Position;
            _dashDirection = move.sqrMagnitude > 0.05f ? move.normalized : Facing;
            Facing = _dashDirection;
            _action = Action.Dash;
            _timer = _stats.dashDuration;
            _invulnerable = Mathf.Max(_invulnerable, _stats.dashInvulnerable);
            _dodgeWindow = _stats.perfectWindow;
            _dodgeLeft = _stats.dashInvulnerable;
            _ghostTimer = 0;
            _perfectUsed = false;
            _squash = -0.28f;
            Game.Fx.Dash(Position, _dashDirection);
            Game.Audio.Play(Sfx.Dash, 0.8f, 0.07f);
            Game.Magic.OnDashTick(Position, true);
        }

        private void TickDash(float dt)
        {
            _velocity = _dashDirection * _stats.dashSpeed;
            _ghostTimer -= dt;
            if (_ghostTimer <= 0)
            {
                _ghostTimer = 0.035f;
                Game.Fx.Afterimage(_model, new Color(1.5f, 0.75f, 0.26f, 0.5f));
            }
            Game.Magic.OnDashTick(Position, false);
            if (_timer > 0) return;
            Game.Magic.OnDashEnd(_dashFrom, Position);
            _action = Action.Free;
            _velocity = _dashDirection * _stats.moveSpeed;
        }

        /// <summary>준비된 마법이 없으면 버퍼만 비운다.</summary>
        private void StartCast()
        {
            Vector3 aim = Position + Facing * Game.Config.magic.castRange * 0.6f;
            if (Game.Input.TryGetAim(out Vector3 point)) aim = point;
            else
            {
                Enemy near = MagicSystem.Nearest(aim, Game.Config.magic.castRange);
                if (near != null) aim = near.Position;
            }
            if (!Game.Magic.TryCast(_magicSlot, aim)) return;
            _magicBuffer = 0;
            Facing = CombatMath.FlatDirection(aim - Position, Facing);
            _action = Action.Cast;
            _timer = Game.Config.magic.castTime;
            _squash = -0.2f;
        }

        private void StartBurst()
        {
            _burst = 0;
            _dodgeWindow = 0;
            _action = Action.BurstCharge;
            _timer = _stats.burstCharge;
            _invulnerable = _stats.burstCharge + _stats.burstRecover + 0.3f;
            _gatherTimer = 0;
            Game.Time.SlowMotion(0.35f, 0.5f);
            Game.Camera.Punch(2.2f);
            Game.Audio.Play(Sfx.Charge);
        }

        private void ReleaseBurst()
        {
            _action = Action.BurstRecover;
            _timer = _stats.burstRecover;
            _squash = 0.4f;
            Unleash();
        }

        private void Unleash()
        {
            Game.Fx.Burst(Position, _stats.burstRadius);
            Game.Fx.Swing(Position + Vector3.up * 0.6f, Facing, 359, _stats.burstRadius * 0.8f, false, 0.5f, new Color(3, 1.2f, 0.35f), new Color(6, 4.2f, 2));
            Game.Camera.Shake(Game.Feel.burstShake);
            Game.Screen.Pulse(1.6f);
            Game.Screen.Flash(0.35f);
            Game.Time.HitStop(0.12f, Game.Feel.hitStopScale);
            Game.Audio.Play(Sfx.Burst);
            Game.Director.OnPlayerHit(true);
            Game.Projectiles.Clear();
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                Vector3 to = CombatMath.Flat(enemy.Position - Position);
                if (!enemy.Targetable || to.magnitude > _stats.burstRadius + enemy.Radius) continue;
                enemy.TakeHit(Hit.Spell(_stats.burstDamage, CombatMath.FlatDirection(to, Facing), _stats.burstKnockback, true));
            }
            Game.Magic.OnBurst(Position);
        }

        /// <param name="touch">공격이 아니라 몸에 닿은 것. 보스에게 돌진하기만 해도 새벽빛이 터지면 안 되므로 완벽한 회피로 치지 않는다.</param>
        /// <param name="attacker">때린 적. 보스일 때만 패링할 수 있다.</param>
        /// <returns>공격이 닿아 사라져야 하면 true. 회피 중이면 false.</returns>
        public bool TryHurt(Vector3 direction, bool touch = false, Enemy attacker = null)
        {
            if (!Alive || !Controllable) return false;
            if (_parryWindow > 0 && !touch && attacker is BossEnemy boss)
            {
                Deflect(boss);
                return true;
            }
            if (_dodgeWindow > 0 && !touch)
            {
                PerfectDodge();
                return false;
            }
            if (_invulnerable > 0 || _hurtGuard > 0) return false;
            if (Game.Magic.Shield.Absorb())
            {
                _invulnerable = Game.Config.magic.shieldInvulnerable;
                return true;
            }

            if (Health.Current <= 1 && Game.Magic.Phoenix.Rise())
            {
                Health.Heal(Game.Magic.Phoenix.Level.count - 1);
                _hurtGuard = Game.Config.magic.phoenixGuard;
                return true;
            }

            Health.Damage(1);
            Game.Run.HurtCount++;
            Game.Run.BreakChain();
            _hurtGuard = _stats.hurtInvulnerable;
            _knock = direction * _stats.hurtKnockback;
            _flash = 1;
            _squash = 0.3f;
            Game.Time.HitStop(Game.Feel.hurtHitStop, Game.Feel.hitStopScale);
            Game.Camera.Shake(Game.Feel.hurtShake);
            Game.Camera.Kick(direction, 1.2f);
            Game.Screen.Hurt();
            Game.Audio.Play(Sfx.Hurt);
            Game.Fx.Sparkle(Position + Vector3.up, new Color(1, 0.3f, 0.25f), 14);
            Game.Ui.Hud.OnPlayerHurt();
            if (!Alive)
            {
                _action = Action.Down;
                _velocity = Vector3.zero;
                Game.Director.OnPlayerDown();
            }
            return true;
        }

        private void PerfectDodge()
        {
            if (_perfectUsed) return;
            _perfectUsed = true;
            // 적과 탄을 훑는 도중에 불린다. 새벽빛은 탄을 지우므로 다음 차례에 터뜨린다.
            _freeBurst = true;
            Game.Run.PerfectDodges++;
            GainBurst(_stats.burstPerPerfectDodge);
            Game.Time.SlowMotion(Game.Feel.perfectDodgeScale, Game.Feel.perfectDodgeTime);
            Game.Screen.Pulse(1);
            Game.Fx.Ring(Position, 6, 0.45f, new Color(0.6f, 0.9f, 1));
            Game.Audio.Play(Sfx.Perfect);
            Game.Ui.Numbers.Text(Position + Vector3.up * 2.2f, "완벽한 회피", new Color(0.7f, 0.93f, 1), 34);
            Game.Magic.OnPerfectDodge();
        }

        public void ReviveAt(Vector3 position)
        {
            Health.Refill();
            Place(position, Vector3.forward);
        }

        public void Destroy()
        {
            _scarfA.Destroy();
            _scarfB.Destroy();
            _counter.Destroy();
            _model.Destroy();
        }

        private void Animate(float dt)
        {
            float speed = _velocity.magnitude;
            float run = Mathf.Clamp01(speed / _stats.moveSpeed);
            _stride += dt * Mathf.Lerp(2.2f, 13, run);
            Transform root = _model.Root;
            root.position = Position;
            root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(Facing), 1 - Mathf.Exp(-28 * dt));
            root.localScale = new Vector3(1 + _squash * 0.45f, 1 - _squash * 0.5f, 1 + _squash * 0.45f);

            if (_action == Action.Backstep) Flip(root);
            _light.transform.position = Position + Vector3.up * Game.Feel.playerLightHeight + Facing * 0.5f;

            float swingGoal = 62, twistGoal = 0, lift = 0.8f, bladePitch = 24;
            float follow = 14;
            var hold = Vector3.zero;
            if (_action == Action.Windup || _action == Action.Swing || _action == Action.Recover)
            {
                AttackStep step = _stats.combo[_step];
                float side = _step % 2 == 1 ? -1 : 1;
                float half = step.heavy ? 175 : Mathf.Min(175, Game.Run.SwordArc(step) * 0.5f + 14);
                bladePitch = 2;
                if (_action == Action.Windup)
                {
                    swingGoal = -side * half;
                    twistGoal = -side * 34;
                    follow = 40;
                }
                else
                {
                    float t = _action == Action.Swing ? CombatMath.EaseOut(1 - _timer / _swingTime) : 1;
                    _swingAngle = Mathf.Lerp(-side * half, side * half, t);
                    swingGoal = _swingAngle;
                    twistGoal = side * 30;
                    follow = 60;
                }
            }
            else if (_action == Action.Dash)
            {
                swingGoal = 150;
                bladePitch = 10;
                lift = 0.7f;
            }
            else if (_action == Action.Cast)
            {
                swingGoal = 12;
                bladePitch = -72;
                lift = 1.25f;
                follow = 45;
            }
            else if (_action == Action.BurstCharge || _action == Action.BurstRecover)
            {
                swingGoal = 0;
                bladePitch = _action == Action.BurstCharge ? -86 : 68;
                lift = _action == Action.BurstCharge ? 1.35f : 0.7f;
                follow = 26;
            }
            else if (_action == Action.Guard)
            {
                // 칼을 몸 앞에 가로로 세운다.
                swingGoal = 82;
                bladePitch = -14;
                lift = 1.05f;
                hold = new Vector3(-0.85f, 0, 0.55f);
                follow = 70;
            }
            else if (_action == Action.Backstep || _action == Action.Stance)
            {
                swingGoal = 158;
                twistGoal = 52;
                bladePitch = 8;
                lift = 0.68f;
                follow = _action == Action.Stance ? 50 : 20;
            }
            else if (_action == Action.Counter)
            {
                swingGoal = _cut % 2 == 1 ? 135 : -135;
                twistGoal = swingGoal * 0.3f;
                bladePitch = 2;
                follow = 46;
            }
            else if (_action == Action.Down)
            {
                swingGoal = 40;
                bladePitch = 78;
                lift = 0.9f;
            }

            float k = 1 - Mathf.Exp(-follow * dt);
            _swingAngle = Mathf.Lerp(_swingAngle, swingGoal, k);
            _bodyTwist = Mathf.Lerp(_bodyTwist, twistGoal, k);
            Quaternion weapon = Quaternion.Euler(0, _swingAngle, 0) * Quaternion.Euler(bladePitch, 0, 0);
            _model.Weapon.localRotation = Quaternion.Slerp(_model.Weapon.localRotation, weapon, _action == Action.Swing ? 1 : k);
            _model.Weapon.localScale = Vector3.one * (Game.Run.SwordRange(_stats.combo[0]) / _stats.combo[0].range);
            _model.Weapon.localPosition = Vector3.Lerp(_model.Weapon.localPosition, new Vector3(0, lift, 0) + hold, k);

            float bob = Mathf.Abs(Mathf.Sin(_stride)) * 0.12f * run + Mathf.Sin(_stride) * 0.025f * (1 - run);
            float lean = _action == Action.Dash ? 38 : _action == Action.Stance ? 24 : _action == Action.Counter ? 16 : run * 13;
            if (_action == Action.Down)
            {
                bob = -0.25f;
                lean = 34;
            }
            _model.Body.localPosition = new Vector3(0, 0.25f + bob, 0);
            _model.Body.localRotation = Quaternion.Euler(lean, _bodyTwist, Mathf.Sin(_stride) * 5 * run);
            _model.Head.localRotation = Quaternion.Euler(-lean * 0.65f, -_bodyTwist * 0.7f, 0);
            ShowGuard();

            _scarfA.Tick(dt);
            _scarfB.Tick(dt);
        }

        /// <summary>맞은 뒤 무적인 동안 하얗게 비친다. 끝나기 직전에는 깜빡인다.</summary>
        private void ShowGuard()
        {
            FeelSettings feel = Game.Feel;
            bool guarded = Alive && _hurtGuard > 0;
            if (guarded && _hurtGuard < feel.guardEnding) guarded = Mathf.Repeat(_hurtGuard * feel.guardBlinks, 1) < 0.5f;
            _model.SetAlpha(guarded ? feel.guardAlpha : 1);
            _model.SetFlash(Mathf.Max(Mathf.Clamp01(_flash), guarded ? feel.guardWhite : 0), guarded ? feel.guardColor : (Color?)null);
        }
    }
}
