using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>새벽빛을 쓴 자리에 작은 해가 남아 적을 끌어당기고 태운다. 합체 "초신성"이 있으면 질 때 터진다.</summary>
    public sealed class SunAbility : Ability
    {
        private struct Star
        {
            public Transform Core;
            public Vector3 Center;
            public float Left, Tick;
        }

        private static readonly Color Gold = new Color(1, 0.68f, 0.26f);
        private readonly List<Star> _suns = new List<Star>();
        private readonly PropPool _cores;

        public SunAbility(GameConfig config, Transform root) : base(UpgradeKind.Sun)
        {
            var kit = new MeshKit(311) { Variation = 0 };
            kit.Rock(Vector3.one * 0.55f, new Color(1, 0.72f, 0.28f, 0.6f), 0.04f, 10);
            for (int i = 0; i < 12; i++)
                kit.At(Quaternion.Euler(0, i * 30, 0) * Vector3.forward * 0.72f, new Vector3(90, i * 30, 0)).Crystal(0.11f, i % 2 == 0 ? 0.62f : 0.36f, 0.05f, 4, new Color(1, 0.55f, 0.16f, 0.55f));
            _cores = new PropPool("Suns", kit.Build("Sun"), config.toon, root);
        }

        public override void OnBurst(Vector3 center)
        {
            Transform core = _cores.Take();
            core.localScale = Vector3.zero;
            _suns.Add(new Star { Core = core, Center = center, Left = Level.seconds });
        }

        public override void Tick(float dt)
        {
            for (int i = _suns.Count - 1; i >= 0; i--)
            {
                Star sun = _suns[i];
                sun.Left -= dt;
                if (sun.Left <= 0)
                {
                    PropPool.Return(sun.Core);
                    _suns.RemoveAt(i);
                    Set(sun.Center);
                    continue;
                }
                float size = Level.radius * 0.3f * Mathf.Clamp01((Level.seconds - sun.Left) * 4) * Mathf.Clamp01(sun.Left * 3);
                sun.Core.SetPositionAndRotation(sun.Center + Vector3.up * (3.2f + 0.12f * Mathf.Sin(Time.time * 3)), Quaternion.Euler(18, Time.time * 90, 0));
                sun.Core.localScale = Vector3.one * size;
                foreach (Enemy enemy in Game.Enemies)
                    if (CombatMath.Flat(enemy.Position - sun.Center).magnitude < Level.radius * 1.6f + enemy.Radius) enemy.Pull(sun.Center, Stats.sunPull, dt);
                Vector2 c = Random.insideUnitCircle * Level.radius;
                Game.Fx.Flame(sun.Center + new Vector3(c.x, 0.1f, c.y), 0.7f);
                sun.Tick -= dt;
                if (sun.Tick <= 0)
                {
                    sun.Tick += Stats.burnTick;
                    Game.Fx.Glow(sun.Center, Level.radius * 2.4f, Stats.burnTick * 1.8f, Gold * 0.35f);
                    Game.Fx.Ring(sun.Center, Level.radius * 2, Stats.burnTick, Gold * 0.6f);
                    MagicSystem.Touch(sun.Center, Level.radius, Level.damage * Stats.burnTick);
                }
                _suns[i] = sun;
            }
        }

        private static void Set(Vector3 center)
        {
            UpgradeLevel nova = Game.Run.Current(UpgradeKind.Supernova);
            if (nova == null)
            {
                Game.Fx.Sparkle(center + Vector3.up * 3.2f, Gold, 16);
                return;
            }
            Game.Magic.Blast(center, nova.radius, nova.damage, 16, 0, Gold);
            Game.Magic.Bolts.Spray(center, nova.count, nova.damage * 0.25f, Gold);
            Game.Fx.Burst(center, nova.radius);
            Game.Camera.Shake(0.7f);
            Game.Audio.Play(Sfx.Burst, 0.9f, 0.08f);
        }

        public override void Clear()
        {
            _suns.Clear();
            _cores.ReturnAll();
        }
    }
}
