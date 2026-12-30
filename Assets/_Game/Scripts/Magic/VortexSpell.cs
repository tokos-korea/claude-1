using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>적을 한곳으로 끌어모은 뒤 터진다. 탄도 삼킨다.</summary>
    public sealed class VortexSpell : Spell
    {
        private struct Well
        {
            public Transform Core;
            public Vector3 Center;
            public float Left, Ring;
        }

        private static readonly Color Void = new Color(0.7f, 0.45f, 1);
        private readonly List<Well> _wells = new List<Well>();
        private readonly PropPool _cores;

        public VortexSpell(GameConfig config, Transform root) : base(UpgradeKind.Vortex)
        {
            var kit = new MeshKit(303) { Variation = 0 };
            kit.Rock(Vector3.one * 0.5f, new Color(0.04f, 0.02f, 0.09f, 0), 0.05f, 9);
            kit.At(Vector3.zero, new Vector3(90, 0, 0)).Torus(0.95f, 0.07f, 22, new Color(0.72f, 0.45f, 1, 1));
            kit.At(Vector3.zero, new Vector3(70, 0, 0)).Torus(1.35f, 0.035f, 26, new Color(0.9f, 0.7f, 1, 1));
            _cores = new PropPool("Vortex", kit.Build("Vortex"), config.toon, root);
        }

        protected override void Cast(Vector3 aim)
        {
            Transform core = _cores.Take();
            core.localScale = Vector3.zero;
            _wells.Add(new Well { Core = core, Center = aim, Left = Level.seconds });
            Game.Fx.Ring(aim, Level.radius * 2, 0.5f, Void);
            Game.Audio.Play(Sfx.SpellVoid);
        }

        public override void Tick(float dt)
        {
            for (int i = _wells.Count - 1; i >= 0; i--)
            {
                Well well = _wells[i];
                well.Left -= dt;
                if (well.Left <= 0)
                {
                    PropPool.Return(well.Core);
                    _wells.RemoveAt(i);
                    Game.Magic.Blast(well.Center, Level.radius * 0.8f, Level.damage, Stats.vortexKnockback, 0, Void);
                    Game.Audio.Play(Sfx.Burst, 0.5f, 0.05f);
                    continue;
                }
                float age = Level.seconds - well.Left;
                float size = Level.radius * 0.24f * CombatMath.EaseOut(age * 4) * Mathf.Lerp(0.55f, 1, Mathf.Clamp01(well.Left * 5));
                well.Core.localScale = Vector3.one * size;
                well.Core.SetPositionAndRotation(well.Center + Vector3.up * 1.1f, Quaternion.Euler(Mathf.Sin(age * 5) * 12, age * 540, 0));
                well.Ring -= dt;
                if (well.Ring <= 0)
                {
                    well.Ring = 0.24f;
                    Game.Fx.Ring(well.Center, Level.radius * 2, 0.35f, Void * 0.45f);
                }
                Game.Fx.Swirl(well.Center + Vector3.up * 0.8f, Level.radius, Void);
                Game.Projectiles.Cut(well.Center, Vector3.forward, Level.radius * 0.6f, 360);
                foreach (Enemy enemy in Game.Enemies)
                    if (CombatMath.Flat(enemy.Position - well.Center).magnitude < Level.radius + enemy.Radius) enemy.Pull(well.Center, Stats.vortexPull, dt);
                _wells[i] = well;
            }
        }

        public override void Clear()
        {
            _wells.Clear();
            _cores.ReturnAll();
        }
    }
}
