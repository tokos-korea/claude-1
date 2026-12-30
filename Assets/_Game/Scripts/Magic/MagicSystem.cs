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
            public bool Quiet;
        }

        private readonly Ability[] _abilities;
        private readonly List<Spell> _spells = new List<Spell>();
        private readonly List<PendingBlast> _blasts = new List<PendingBlast>();
        private readonly MagicStats _stats;
        private float _gap;
        private int _next;

        public ShieldAbility Shield { get; }
        public StormSpell Storm { get; }
        public InfernoAbility Inferno { get; }
        public IReadOnlyList<Spell> Spells => _spells;
        /// <summary>E키를 누르면 나갈 마법. 준비된 것이 없으면 null.</summary>
        public Spell Next
        {
            get
            {
                if (_gap > 0) return null;
                for (int i = 0; i < _spells.Count; i++)
                {
                    Spell spell = _spells[(_next + i) % _spells.Count];
                    if (spell.Ready) return spell;
                }
                return null;
            }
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
            _abilities = new Ability[]
            {
                new MeteorSpell(config, root), new FrostSpell(config, root), Storm, new VortexSpell(config, root),
                new CrescentAbility(config, root), new ThunderAbility(), new EmberAbility(),
                new AfterimageAbility(), new GaleAbility(),
                new OrbitAbility(config, root), new SwordsAbility(config, root), Shield,
                Inferno, new ShatterAbility()
            };
            foreach (Ability ability in _abilities)
                if (ability is Spell spell) _spells.Add(spell);
        }

        /// <summary>제목과 엔딩에서는 떠다니는 것이 주인공을 가리지 않게 숨긴다.</summary>
        public bool Visible { set => _root.SetActive(value); }

        public void Tick(float dt)
        {
            _gap -= dt;
            foreach (Spell spell in _spells) spell.Recharge(dt);
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.Tick(dt);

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
        public bool TryCast(Vector3 aim)
        {
            Spell spell = Next;
            if (spell == null) return false;
            _next = _spells.IndexOf(spell) + 1;
            _gap = _stats.spellGap;
            Vector3 origin = Game.Player.Position;
            spell.Use(origin + Vector3.ClampMagnitude(CombatMath.Flat(aim - origin), _stats.castRange));
            return true;
        }

        /// <summary>적만 다치는 폭발. 처치가 또 폭발을 부를 수 있어서 바로 터뜨리지 않고 차례를 기다린다.</summary>
        public void Blast(Vector3 center, float radius, float damage, float knockback, float delay) =>
            _blasts.Add(new PendingBlast { Center = center, Radius = radius, Damage = damage, Knockback = knockback, Left = delay, Quiet = true });

        /// <param name="burn">0보다 크면 맞은 적이 이만큼 (초당 피해) 탄다.</param>
        public void Blast(Vector3 center, float radius, float damage, float knockback, float delay, Color color, float burn = 0) =>
            _blasts.Add(new PendingBlast { Center = center, Radius = radius, Damage = damage, Knockback = knockback, Left = delay, Color = color, Burn = burn });

        private void Explode(PendingBlast blast)
        {
            if (!blast.Quiet)
            {
                Game.Fx.Blast(blast.Center, blast.Radius, blast.Color);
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

        public void OnHeavySwing(Vector3 origin, Vector3 direction)
        {
            foreach (Ability ability in _abilities)
                if (ability.Owned) ability.OnHeavySwing(origin, direction);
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
        }

        public void Clear()
        {
            _blasts.Clear();
            foreach (Ability ability in _abilities) ability.Clear();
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
