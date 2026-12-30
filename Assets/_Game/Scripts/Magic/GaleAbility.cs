using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>회피로 적을 스치면 벤다. count만큼 회피도 늘어난다.</summary>
    public sealed class GaleAbility : Ability
    {
        private static readonly Color Wind = new Color(0.55f, 1, 0.8f);
        private readonly HashSet<Enemy> _cut = new HashSet<Enemy>();

        public GaleAbility() : base(UpgradeKind.Gale) { }

        public override void OnDashTick(Vector3 position, bool first)
        {
            if (first)
            {
                _cut.Clear();
                Game.Fx.Swing(position + Vector3.up * 0.7f, Game.Player.Facing, 300, Level.radius * 1.5f, false, 0.26f, new Color(0.8f, 2.6f, 1.9f), new Color(2, 4.5f, 3.6f));
            }
            Game.Fx.Trail(position + Vector3.up * 0.8f, Wind * 0.5f, Level.radius, 0.2f);
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                Vector3 to = CombatMath.Flat(enemy.Position - position);
                if (!enemy.Targetable || _cut.Contains(enemy) || to.magnitude > Level.radius + enemy.Radius) continue;
                _cut.Add(enemy);
                enemy.TakeHit(Hit.Spell(Level.damage, CombatMath.FlatDirection(to, Vector3.forward), 5));
                Game.Fx.Swing(enemy.Center, Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward, 160, 1.7f, false, 0.2f, new Color(0.8f, 2.6f, 1.9f), new Color(2, 4.5f, 3.6f), Random.Range(-40, 40));
                Game.Audio.Play(Sfx.Hit, 0.6f, 0.15f);
            }
        }
    }
}
