using UnityEngine;

namespace Dawn
{
    /// <summary>새벽빛을 쓰면 잠시 검이 빨라지고, 벨 때마다 칼날이 나가고, 회피가 줄지 않는다.</summary>
    public sealed class NoonAbility : Ability
    {
        private static readonly Color Sun = new Color(1, 0.84f, 0.4f);
        private float _left;

        public bool Active => Owned && _left > 0;
        /// <summary>검의 속도 배수.</summary>
        public float Speed => Active ? 1 + Level.percent / 100 : 1;

        public NoonAbility() : base(UpgradeKind.Noon) { }

        public override void OnBurst(Vector3 center)
        {
            _left = Level.seconds;
            Game.Ui.Numbers.Text(center + Vector3.up * 2.6f, "한낮", Sun, 40);
        }

        public override void OnSwing(Vector3 origin, Vector3 direction)
        {
            if (!Active) return;
            for (int i = 0; i < Level.count; i++)
                Game.Magic.Crescent.Launch(origin, Quaternion.Euler(0, (i - (Level.count - 1) * 0.5f) * Stats.crescentSpread, 0) * direction, Stats.noonBlade, Level.damage);
        }

        public override void Tick(float dt)
        {
            if (_left <= 0) return;
            _left -= dt;
            Vector3 at = Game.Player.Position;
            float turn = Time.time * 7;
            for (int i = 0; i < 2; i++)
            {
                float a = turn + i * Mathf.PI;
                Game.Fx.Trail(at + new Vector3(Mathf.Cos(a), 0.5f + 0.4f * Mathf.Sin(turn * 0.7f), Mathf.Sin(a)), Sun * 0.8f, 0.5f, 0.3f);
            }
            if (_left <= 0) Game.Fx.Ring(at, 4, 0.4f, Sun * 0.6f);
        }

        public override void Clear() => _left = 0;
    }
}
