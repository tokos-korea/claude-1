using UnityEngine;

namespace Dawn
{
    /// <summary>세 번째 베기 뒤에 검이 몸 주위를 몇 바퀴 더 돈다. 합체 "검의 폭풍"이 있으면 돌 때마다 칼날을 날린다.</summary>
    public sealed class WhirlAbility : Ability
    {
        private int _left;
        private float _timer;

        public WhirlAbility() : base(UpgradeKind.Whirl) { }

        public override void OnHeavySwing(Vector3 origin, Vector3 direction)
        {
            _left = Level.count;
            _timer = Stats.whirlGap;
        }

        public override void Tick(float dt)
        {
            if (_left <= 0) return;
            _timer -= dt;
            if (_timer > 0) return;
            _timer += Stats.whirlGap;
            _left--;
            Vector3 at = Game.Player.Position;
            Vector3 facing = Quaternion.Euler(0, _left * 97, 0) * Game.Player.Facing;
            Game.Fx.Swing(at + Vector3.up * (0.6f + _left % 2 * 0.4f), facing, 359, Level.radius * 1.06f, _left % 2 == 1, 0.26f, new Color(2.8f, 1.6f, 0.5f), new Color(5, 4, 2.4f), _left % 2 == 1 ? 6 : -6);
            Game.Audio.Play(Sfx.Swing, 0.55f, 0.15f);
            bool hit = false;
            for (int i = Game.Enemies.Count - 1; i >= 0; i--)
            {
                if (i >= Game.Enemies.Count) continue;
                Enemy enemy = Game.Enemies[i];
                Vector3 to = CombatMath.Flat(enemy.Position - at);
                if (!enemy.Targetable || to.magnitude > Level.radius + enemy.Radius) continue;
                hit |= enemy.TakeHit(Hit.Spell(Level.damage, CombatMath.FlatDirection(to, facing), Stats.whirlKnockback));
            }
            if (hit) Game.Audio.Play(Sfx.Hit, 0.6f, 0.15f);
            Game.Projectiles.Cut(at, facing, Level.radius, 360);

            UpgradeLevel storm = Game.Run.Current(UpgradeKind.SwordStorm);
            if (storm == null) return;
            for (int i = 0; i < storm.count; i++)
                Game.Magic.Crescent.Launch(at, Quaternion.Euler(0, i * 360f / storm.count, 0) * facing, storm.radius, storm.damage);
            Game.Audio.Play(Sfx.Crescent, 0.5f, 0.12f);
        }

        public override void Clear() => _left = 0;
    }
}
