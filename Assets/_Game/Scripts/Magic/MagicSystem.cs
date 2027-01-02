using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>플레이어의 마법과 능력을 모아 두고, 검·회피·처치 순간을 알려 준다.</summary>
    public sealed class MagicSystem
    {
        private struct PendingBlast
        {
            public Vector3 Center;
            public Color Color;
            public float Radius, Damage, Knockback, Left, Burn;
            public bool Quiet, Killed;
        }

        private readonly Ability[] _abilities;
        private readonly List<Spell> _spells = new List<Spell>();
        private readonly List<PendingBlast> _blasts = new List<PendingBlast>();
        private readonly MagicStats _stats;
        public ShieldAbility Shield { get; }
        public StormSpell Storm { get; }
        public InfernoAbility Inferno { get; }
        public CrescentAbility Crescent { get; }
        public NoonAbility Noon { get; }
        public PhoenixAbility Phoenix { get; }
        public ExecuteAbility Execute { get; }
        /// <summary>적을 찾아 날아가는 빛. 여러 능력이 함께 쓴다.</summary>
        public LightBolts Bolts { get; }

        /// <summary>slot번째 칸의 마법. 비었으면 null.</summary>
        public Spell SpellAt(int slot)
        {
            UpgradeDefinition upgrade = Game.Run.SpellAt(slot);
            if (upgrade == null) return null;
            foreach (Spell spell in _spells)
                if (spell.Kind == upgrade.kind) return spell;
            return null;
        }

        private readonly GameObject _root;

        public MagicSystem(GameConfig config, Transform parent)
        {
            _stats = config.magic;
            Transform root = new GameObject("Magic").transform;
            _root = root.gameObject;
            root.SetParent(parent, false);
            Shield = new ShieldAbility(config, root);
            Storm = new StormSpell();
            Inferno = new InfernoAbility();
            Crescent = new CrescentAbility(config, root);
            Noon = new NoonAbility();
            Phoenix = new PhoenixAbility();
            Execute = new ExecuteAbility();
            Bolts = new LightBolts(config, root);
            _abilities = new Ability[]
            {
                new MeteorSpell(config, root), new FrostSpell(config, root), Storm, new VortexSpell(config, root), new RaySpell(config, root),
                Crescent, new ThunderAbility(), new EmberAbility(),
                new AfterimageAbility(), new GaleAbility(),
                new OrbitAbility(config, root), new SwordsAbility(config, root), Shield,
                new WhirlAbility(), new MarkAbility(config, root), new ReflectAbility(),
                new CounterAbility(), new FlamestepAbility(),
                new EchoAbility(), Noon, new SunAbility(config, root),
                Phoenix, new StardustAbility(), new OvercastAbility(), Execute, new WhimAbility(),
                Inferno, new ShatterAbility()
            };
            foreach (Ability ability in _abilities)
                if (ability is Spell spell) _spells.Add(spell);
        }

        /// <summary>제목과 엔딩에서는 떠다니는 것이 주인공을 가리지 않게 숨긴다.</summary>
        public bool Visible { set => _root.SetActive(value); }

        public void Tick(float dt)
        {
            float haste = 1 + (Game.Run.Current(UpgradeKind.Overcast)?.percent ?? 0) / 100;
            foreach (Spell spell in _spells) spell.Recharge(dt * haste);
            Bolts.Tick(dt);
            foreach (Ability ability in _abilities)
                if (ability.Running) ability.Tick(dt);

            for (int i = _blasts.Count - 1; i >= 0; i--)
            {
                PendingBlast blast = _blasts[i];
                blast.Left -= dt;
                _blasts[i] = blast;
                if (blast.Left > 0) continue;
                _blasts.RemoveAt(i);
                Explode(blast);
            }
        }

        /// <returns>마법이 나갔으면 true.</returns>
        public bool TryCast(int slot, Vector3 aim)
        {
            Spell spell = SpellAt(slot);
            if (spell == null || !spell.Ready) return false;
            Vector3 origin = Game.Player.Position;
            aim = origin + Vector3.ClampMagnitude(CombatMath.Flat(aim - origin), _stats.castRange);
            spell.Use(aim);
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.OnCast(spell, aim);
            return true;
        }

        /// <summary>적만 다치는 폭발. 처치가 또 폭발을 부를 수 있어서 바로 터뜨리지 않고 차례를 기다린다.</summary>
        public void Blast(Vector3 center, float radius, float damage, float knockback, float delay) =>
            _blasts.Add(new PendingBlast { Center = center, Radius = radius, Damage = damage, Knockback = knockback, Left = delay, Quiet = true });

        /// <param name="burn">0보다 크면 맞은 적이 이만큼 (초당 피해) 탄다.</param>
        /// <param name="killed">쓰러진 적이 터지는 것이면 true.</param>
        public void Blast(Vector3 center, float radius, float damage, float knockback, float delay, Color color, float burn = 0, bool killed = false) =>
            _blasts.Add(new PendingBlast { Center = center, Radius = radius, Damage = damage, Knockback = knockback, Left = delay, Color = color, Burn = burn, Killed = killed });

        private void Explode(PendingBlast blast)
        {
            if (!blast.Quiet)
            {
                Game.Fx.Blast(blast.Center, blast.Radius, blast.Color, blast.Killed);
                Game.Camera.Shake(_stats.blastShake);
            }
            bool hit = false;
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                Vector3 to = CombatMath.Flat(enemy.Position - blast.Center);
                if (!enemy.Targetable || to.magnitude > blast.Radius + enemy.Radius) continue;
                if (blast.Burn > 0) enemy.Ignite(blast.Burn, Game.Run.Current(UpgradeKind.Ember)?.seconds ?? 2);
                hit |= enemy.TakeHit(Hit.Spell(blast.Damage, CombatMath.FlatDirection(to, Vector3.forward), blast.Knockback));
            }
            if (hit && !blast.Quiet) Game.Time.HitStop(_stats.blastHitStop, Game.Feel.hitStopScale);
        }

        /// <param name="heavy">세 번째 베기.</param>
        public void OnSwing(Vector3 origin, Vector3 direction, bool heavy)
        {
            foreach (Ability ability in _abilities)
            {
                if (!ability.Owned) continue;
                ability.OnSwing(origin, direction);
                if (heavy) ability.OnHeavySwing(origin, direction);
            }
        }

        public void OnCut(int shots)
        {
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.OnCut(shots);
        }

        public void OnPerfectDodge()
        {
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.OnPerfectDodge();
        }

        public void OnBurst(Vector3 center)
        {
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.OnBurst(center);
        }

        public void OnHit(Enemy enemy)
        {
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.OnHit(enemy);
        }

        public void OnKill(Enemy enemy)
        {
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.OnKill(enemy);
        }

        public void OnDashTick(Vector3 position, bool first)
        {
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.OnDashTick(position, first);
        }

        public void OnDashEnd(Vector3 from, Vector3 to)
        {
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.OnDashEnd(from, to);
        }

        /// <summary>새로 얻은 마법은 바로 써 볼 수 있게 한다.</summary>
        public void OnUpgraded(UpgradeKind kind)
        {
            foreach (Spell spell in _spells)
                if (spell.Kind == kind) spell.Refresh();
            if (kind == UpgradeKind.Shield) Shield.Refresh();
        }

        public void Refresh()
        {
            foreach (Spell spell in _spells) spell.Refresh();
            Shield.Refresh();
            Phoenix.Refresh();
        }

        public void Clear()
        {
            _blasts.Clear();
            Bolts.Clear();
            foreach (Ability ability in _abilities) ability.Clear();
        }

        /// <summary>범위 안의 적에게 계속 닿는 약한 피해를 준다.</summary>
        public static void Touch(Vector3 center, float radius, float damage)
        {
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                if (enemy.Targetable && CombatMath.Flat(enemy.Position - center).magnitude <= radius + enemy.Radius) enemy.TakeHit(Hit.Touch(damage, Vector3.zero));
            }
        }

        /// <summary>조건에 맞는 가장 가까운 적.</summary>
        public static Enemy Nearest(Vector3 point, float range, HashSet<Enemy> skip = null)
        {
            Enemy best = null;
            float bestDistance = range * range;
            foreach (Enemy enemy in Game.Enemies)
            {
                if (!enemy.Targetable || enemy.Health.Dead || (skip != null && skip.Contains(enemy))) continue;
                float d = CombatMath.Flat(enemy.Position - point).sqrMagnitude;
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = enemy;
            }
            return best;
        }
    }
}
