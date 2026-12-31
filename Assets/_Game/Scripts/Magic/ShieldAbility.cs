using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>한 번의 공격을 대신 막고 터진다. 시간이 지나면 다시 생긴다. count는 도는 빛 조각 수다.</summary>
    public sealed class ShieldAbility : Ability
    {
        private static readonly Color Pale = new Color(1, 0.93f, 0.72f);
        private readonly List<Transform> _plates = new List<Transform>();
        private readonly PropPool _pool;
        private float _left;
        private float _show;

        public bool Ready => Owned && _left <= 0;
        public float Charge => Owned ? 1 - Mathf.Clamp01(_left / Mathf.Max(0.01f, Level.cooldown)) : 0;

        public ShieldAbility(GameConfig config, Transform root) : base(UpgradeKind.Shield) =>
            _pool = new PropPool("Shield", new MeshKit(307) { Variation = 0 }
                .Crystal(0.19f, 0.46f, 0.46f, 4, ModelFactory.Rgb("#DC9830", 0.24f))
                .Crystal(0.22f, 0.28f, 0.28f, 4, ModelFactory.Rgb("#FFE6A3", 0.38f)).Build("Plate"), config.toon, root);

        public void Refresh() => _left = 0;

        public override void Tick(float dt)
        {
            bool before = _left > 0;
            _left -= dt;
            if (before && _left <= 0)
            {
                Game.Audio.Play(Sfx.Ready, 0.6f);
                Game.Fx.Ring(Game.Player.Position, 3, 0.4f, Pale);
            }
            while (_plates.Count < Level.count) _plates.Add(_pool.Take());
            _show = Mathf.MoveTowards(_show, _left <= 0 ? 1 : 0, dt * 5);
            for (int i = 0; i < _plates.Count; i++)
            {
                Quaternion turn = Quaternion.Euler(0, Time.time * -110 + 360f / _plates.Count * i, 0);
                _plates[i].SetPositionAndRotation(Game.Player.Position + turn * new Vector3(0, 0.9f, 0.95f), turn);
                _plates[i].localScale = new Vector3(1, 1, 0.35f) * _show;
            }
        }

        /// <returns>대신 막았으면 true.</returns>
        public bool Absorb()
        {
            if (!Ready) return false;
            _left = Level.cooldown;
            _show = 0;
            Vector3 at = Game.Player.Position;
            Game.Magic.Blast(at, Level.radius, Level.damage, Stats.shieldKnockback, 0, Pale);
            Game.Projectiles.Cut(at, Vector3.forward, Level.radius, 360);
            Game.Time.HitStop(0.1f, Game.Feel.hitStopScale);
            Game.Camera.Shake(0.5f);
            Game.Audio.Play(Sfx.ShieldBreak);
            Game.Ui.Numbers.Text(at + Vector3.up * 2.2f, "방패가 막음", Pale, 34);
            return true;
        }

        public override void Clear()
        {
            _plates.Clear();
            _pool.ReturnAll();
        }
    }
}
