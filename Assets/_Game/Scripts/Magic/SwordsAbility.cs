using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>등 뒤에 뜬 빛의 검이 스스로 적을 찾아 날아간다.</summary>
    public sealed class SwordsAbility : Ability
    {
        private sealed class Blade
        {
            public Transform Item;
            public Enemy Target;
            public Vector3 Position;
            public float Wait;
        }

        private static readonly Color Pale = new Color(1, 0.9f, 0.6f);
        private readonly List<Blade> _blades = new List<Blade>();
        private readonly HashSet<Enemy> _taken = new HashSet<Enemy>();
        private readonly PropPool _pool;

        public SwordsAbility(GameConfig config, Transform root) : base(UpgradeKind.Swords) =>
            _pool = new PropPool("LightSwords", new MeshKit(306) { Variation = 0 }
                .Blade(0.24f, 1.3f, 0.06f, ModelFactory.Rgb("#FBE3AA", 0.25f), ModelFactory.Rgb("#FDA528", 0.55f))
                .Box(new Vector3(0.42f, 0.075f, 0.074f), ModelFactory.Rgb("#C88532", 0.18f))
                .At(Vector3.back * 0.11f).Box(new Vector3(0.061f, 0.061f, 0.22f), ModelFactory.Rgb("#B26232")).Build("LightSword"), config.toon, root);

        public override void Tick(float dt)
        {
            while (_blades.Count < Level.count) _blades.Add(new Blade { Item = _pool.Take(), Position = Game.Player.Position, Wait = Level.cooldown * 0.3f * _blades.Count });
            Vector3 facing = Game.Player.Facing;
            Vector3 right = Vector3.Cross(Vector3.up, facing);
            bool fighting = Game.Director.State == GameState.Fighting;
            _taken.Clear();
            foreach (Blade blade in _blades)
                if (blade.Target != null) _taken.Add(blade.Target);
            for (int i = 0; i < _blades.Count; i++)
            {
                Blade blade = _blades[i];
                if (blade.Target != null)
                {
                    Fly(blade, dt);
                    continue;
                }
                float side = i - (_blades.Count - 1) * 0.5f;
                Vector3 home = Game.Player.Position - facing * 0.75f + right * (side * 0.55f) + Vector3.up * (1.75f - Mathf.Abs(side) * 0.16f + Mathf.Sin(Time.time * 2.5f + i) * 0.06f);
                blade.Position = Vector3.Lerp(blade.Position, home, 1 - Mathf.Exp(-14 * dt));
                blade.Wait -= dt;
                float ready = Mathf.Clamp01(1 - blade.Wait / Level.cooldown);
                blade.Item.localScale = Vector3.one * Mathf.Lerp(0.25f, 0.85f, ready);
                blade.Item.SetPositionAndRotation(blade.Position, Quaternion.LookRotation(facing, Vector3.up) * Quaternion.Euler(-62, side * 9, 0));
                if (!fighting || blade.Wait > 0) continue;
                Enemy target = MagicSystem.Nearest(Game.Player.Position, Stats.swordRange, _taken) ?? MagicSystem.Nearest(Game.Player.Position, Stats.swordRange);
                if (target == null) continue;
                blade.Target = target;
                _taken.Add(target);
                blade.Item.localScale = Vector3.one;
                Game.Audio.Play(Sfx.Crescent, 0.3f, 0.2f);
            }
        }

        private void Fly(Blade blade, float dt)
        {
            Enemy target = blade.Target;
            if (target.Health.Dead || !target.Targetable)
            {
                Return(blade);
                return;
            }
            Vector3 to = target.Center - blade.Position;
            float step = Stats.swordSpeed * dt;
            blade.Item.rotation = Quaternion.LookRotation(to.sqrMagnitude > 0.001f ? to : Vector3.forward);
            Game.Fx.Trail(blade.Position, Pale * 0.6f, 0.45f, 0.18f);
            if (to.magnitude > step + target.Radius * 0.5f)
            {
                blade.Position += to.normalized * step;
                blade.Item.position = blade.Position;
                return;
            }
            Return(blade);
            UpgradeLevel storm = Game.Run.Current(UpgradeKind.StormBlade);
            if (storm != null) Game.Magic.Storm.Spread(target, storm.count, storm.damage, storm.radius);
            target.TakeHit(Hit.Spell(Level.damage, CombatMath.FlatDirection(to, Vector3.forward), Stats.swordKnockback));
            Game.Audio.Play(Sfx.Hit, 0.45f, 0.2f);
        }

        private void Return(Blade blade)
        {
            blade.Target = null;
            blade.Wait = Level.cooldown;
            blade.Position = Game.Player.Position + Vector3.up * 1.6f;
        }

        public override void Clear()
        {
            _blades.Clear();
            _pool.ReturnAll();
        }
    }
}
