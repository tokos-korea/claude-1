using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>앞으로 굵은 빛을 뿜는다. 쏘는 동안 커서를 따라 돈다.</summary>
    public sealed class RaySpell : Spell
    {
        private struct Ray
        {
            public Transform Core;
            public Vector3 Direction;
            public float Left, Tick;
        }

        private static readonly Color Light = new Color(1, 0.88f, 0.5f);
        private readonly List<Ray> _rays = new List<Ray>();
        private readonly PropPool _cores;

        public RaySpell(GameConfig config, Transform root) : base(UpgradeKind.Ray) =>
            _cores = new PropPool("Rays", new MeshKit(309) { Variation = 0 }.At(new Vector3(0, 0, 0.5f)).Box(Vector3.one, new Color(1, 0.96f, 0.82f, 1)).Build("Ray"), config.toon, root);

        protected override void Cast(Vector3 aim)
        {
            Transform core = _cores.Take();
            core.localScale = Vector3.zero;
            _rays.Add(new Ray { Core = core, Direction = CombatMath.FlatDirection(aim - Game.Player.Position, Game.Player.Facing), Left = Level.seconds });
            Game.Camera.Shake(0.5f);
            Game.Screen.Flash(0.2f);
            Game.Audio.Play(Sfx.SpellBolt, 0.8f, 0.05f);
            Game.Audio.Play(Sfx.Shoot, 0.8f, 0.05f);
        }

        public override void Tick(float dt)
        {
            for (int i = _rays.Count - 1; i >= 0; i--)
            {
                Ray ray = _rays[i];
                ray.Left -= dt;
                if (ray.Left <= 0)
                {
                    PropPool.Return(ray.Core);
                    _rays.RemoveAt(i);
                    continue;
                }
                PlayerController player = Game.Player;
                Vector3 wish = Game.Input.TryGetAim(out Vector3 point) ? CombatMath.FlatDirection(point - player.Position, ray.Direction) : player.Facing;
                ray.Direction = Vector3.RotateTowards(ray.Direction, wish, Stats.rayTurn * Mathf.Deg2Rad * dt, 0);
                Vector3 origin = player.Position + ray.Direction * 0.7f;
                float width = Level.radius * Mathf.Clamp01(ray.Left * 6) * Mathf.Clamp01((Level.seconds - ray.Left) * 10) * (0.8f + 0.12f * Mathf.Sin(Time.time * 60));
                ray.Core.SetPositionAndRotation(origin + Vector3.up * 0.8f, Quaternion.LookRotation(ray.Direction));
                ray.Core.localScale = new Vector3(width * 0.55f, width * 0.4f, Stats.rayLength);
                ray.Tick -= dt;
                if (ray.Tick <= 0)
                {
                    ray.Tick += Stats.rayTick;
                    Game.Fx.Beam(origin, ray.Direction, Stats.rayLength, Level.radius * 1.2f, Light * 0.35f);
                    Game.Camera.Shake(0.12f);
                    Burn(origin, ray.Direction);
                }
                _rays[i] = ray;
            }
        }

        private void Burn(Vector3 origin, Vector3 direction)
        {
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                Vector3 to = CombatMath.Flat(enemy.Position - origin);
                float along = Vector3.Dot(to, direction);
                if (!enemy.Targetable || along < -enemy.Radius || along > Stats.rayLength || (to - direction * along).magnitude > Level.radius + enemy.Radius) continue;
                enemy.TakeHit(Hit.Touch(Level.damage * Stats.rayTick, direction));
            }
        }

        public override void Clear()
        {
            _rays.Clear();
            _cores.ReturnAll();
        }
    }
}
