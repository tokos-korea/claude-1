using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>커서 자리에 유성이 떨어진다. 단계가 오르면 주변 적에게도 쏟아진다.</summary>
    public sealed class MeteorSpell : Spell
    {
        private struct Falling
        {
            public Transform Rock;
            public Vector3 Target;
            public float Wait, Time;
        }

        private static readonly Color Fire = new Color(1, 0.55f, 0.2f);
        private static readonly Vector3 Sky = new Vector3(-4.5f, 13, 5);

        private readonly List<Falling> _falling = new List<Falling>();
        private readonly HashSet<Enemy> _aimed = new HashSet<Enemy>();
        private readonly PropPool _rocks;

        public MeteorSpell(GameConfig config, Transform root) : base(UpgradeKind.Meteor)
        {
            var kit = new MeshKit(301);
            kit.Rock(Vector3.one * 0.48f, ModelFactory.Rgb("#FF7517", 0.71f), 0.07f, 8);
            for (int i = 0; i < 13; i++)
            {
                float y = i / 6.5f - 0.92f;
                Vector3 axis = Quaternion.Euler(0, i * 137.5f, 0) * new Vector3(0, y, Mathf.Sqrt(1 - y * y));
                kit.At(axis * 0.439f, Quaternion.LookRotation(axis).eulerAngles)
                    .Rock(new Vector3(0.226f, 0.214f, 0.126f), ModelFactory.Rgb(i % 3 == 0 ? "#9A4231" : "#472B3F"), 0.12f, 5);
            }
            _rocks = new PropPool("Meteors", kit.Build("Meteor"), config.toon, root);
        }

        protected override void Cast(Vector3 aim)
        {
            _aimed.Clear();
            Vector3 center = aim;
            for (int i = 0; i < Level.count; i++)
            {
                Enemy enemy = MagicSystem.Nearest(center, i == 0 ? 2.5f : Stats.castRange * 0.7f, _aimed);
                if (enemy != null) _aimed.Add(enemy);
                Vector2 around = Random.insideUnitCircle.normalized * Stats.meteorSpread;
                Vector3 target = enemy != null ? enemy.Position : i == 0 ? center : center + new Vector3(around.x, 0, around.y);
                _falling.Add(new Falling { Target = target, Wait = i * Stats.meteorInterval });
            }
            Game.Audio.Play(Sfx.SpellFire, 0.9f, 0.05f);
        }

        public override void Tick(float dt)
        {
            for (int i = _falling.Count - 1; i >= 0; i--)
            {
                Falling item = _falling[i];
                item.Wait -= dt;
                if (item.Wait <= 0)
                {
                    if (item.Rock == null)
                    {
                        item.Rock = _rocks.Take();
                        item.Rock.localScale = Vector3.one * (Level.radius * 0.5f);
                        Game.Fx.Ring(item.Target, Level.radius * 2, Stats.meteorFall, new Color(1, 0.8f, 0.4f, 0.7f));
                    }
                    item.Time += dt;
                    float t = Mathf.Clamp01(item.Time / Stats.meteorFall);
                    Vector3 p = item.Target + Sky * (1 - t * t);
                    item.Rock.position = p;
                    item.Rock.Rotate(300 * dt, 410 * dt, 0);
                    Game.Fx.Trail(p, Fire, Level.radius * 0.75f, 0.28f);
                    if (t >= 1)
                    {
                        PropPool.Return(item.Rock);
                        _falling.RemoveAt(i);
                        Land(item.Target);
                        continue;
                    }
                }
                _falling[i] = item;
            }
        }

        private void Land(Vector3 at)
        {
            Game.Magic.Blast(at, Level.radius, Level.damage, Stats.meteorKnockback, 0, Fire);
            Game.Audio.Play(Sfx.Burst, 0.45f, 0.12f);
            Game.Camera.Punch(0.7f);
            if (Game.Magic.Inferno.Owned) Game.Magic.Inferno.Ignite(at);
        }

        public override void Clear()
        {
            _falling.Clear();
            _rocks.ReturnAll();
        }
    }
}
