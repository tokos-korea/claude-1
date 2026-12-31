using UnityEngine;

namespace Dawn
{
    /// <summary>쓰러질 공격을 맞으면 되살아나며 터진다. count는 되살아날 때의 체력 칸이다.</summary>
    public sealed class PhoenixAbility : Ability
    {
        private static readonly Color Fire = new Color(1, 0.6f, 0.24f);
        private float _left;

        public bool Ready => Owned && _left <= 0;

        public PhoenixAbility() : base(UpgradeKind.Phoenix) { }

        public void Refresh() => _left = 0;

        public override void Tick(float dt)
        {
            bool before = _left > 0;
            _left -= dt;
            if (before && _left <= 0) Game.Ui.Numbers.Text(Game.Player.Position + Vector3.up * 2.4f, "불씨가 돌아왔다", Fire, 32);
        }

        /// <returns>대신 살아났으면 true.</returns>
        public bool Rise()
        {
            if (!Ready) return false;
            _left = Level.cooldown;
            Vector3 at = Game.Player.Position;
            Game.Magic.Blast(at, Level.radius, Level.damage, Stats.phoenixKnockback, 0, Fire);
            Game.Projectiles.Clear();
            Game.Fx.Burst(at, Level.radius);
            Game.Time.SlowMotion(0.25f, 0.8f);
            Game.Camera.Shake(0.8f);
            Game.Screen.Flash(0.6f);
            Game.Audio.Play(Sfx.Burst);
            Game.Audio.Play(Sfx.Bell, 0.8f);
            Game.Ui.Numbers.Text(at + Vector3.up * 2.4f, "되살아났다", Fire, 44);
            return true;
        }
    }
}
