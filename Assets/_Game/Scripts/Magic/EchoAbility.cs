using UnityEngine;

namespace Dawn
{
    /// <summary>새벽빛이 잠시 뒤 다시 터진다. 대신 게이지가 더 많이 필요하다 (PlayerController.BurstMax).</summary>
    public sealed class EchoAbility : Ability
    {
        private int _left;
        private float _timer;

        public EchoAbility() : base(UpgradeKind.Echo) { }

        public override void OnBurst(Vector3 center)
        {
            _left = Level.count;
            _timer = Stats.echoDelay;
        }

        public override void Tick(float dt)
        {
            if (_left <= 0) return;
            _timer -= dt;
            if (_timer > 0) return;
            _timer += Stats.echoDelay;
            _left--;
            PlayerStats player = Game.Config.player;
            Vector3 at = Game.Player.Position;
            Game.Fx.Burst(at, player.burstRadius);
            Game.Fx.Swing(at + Vector3.up * 0.6f, Game.Player.Facing, 359, player.burstRadius * 0.8f, _left % 2 == 0, 0.45f, new Color(1.2f, 1.7f, 3.4f), new Color(3, 4, 6));
            Game.Camera.Shake(Game.Feel.burstShake * 0.7f);
            Game.Screen.Pulse(1);
            Game.Screen.Flash(0.25f);
            Game.Audio.Play(Sfx.Burst, 0.9f, 0.06f);
            Game.Projectiles.Cut(at, Vector3.forward, player.burstRadius, 360);
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                Vector3 to = CombatMath.Flat(enemy.Position - at);
                if (enemy.Targetable && to.magnitude <= player.burstRadius + enemy.Radius)
                    enemy.TakeHit(Hit.Spell(Level.damage, CombatMath.FlatDirection(to, Vector3.forward), player.burstKnockback * 0.5f, true));
            }
        }

        public override void Clear() => _left = 0;
    }
}
