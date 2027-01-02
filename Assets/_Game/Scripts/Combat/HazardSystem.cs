using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>Sweep, Tile, Curtain, Flood는 한꺼번에 많이 터져서 소리와 흔들림을 줄인 것.</summary>
    public enum HazardStyle { Slam, Beam, Ring, Sweep, Tile, Curtain, Flood }

    /// <summary>예고가 다 차면 터지는 공격. 때린 적이 다른 행동을 하는 동안에도 스스로 이어진다.</summary>
    public sealed class HazardSystem
    {
        private struct Item
        {
            public Telegraph Warning;
            public AttackShape Shape;
            public HazardStyle Style;
            public Color Color;
            public Enemy Owner;
            public float Left;
        }

        private readonly List<Item> _items = new List<Item>();

        /// <param name="owner">때리는 적. 보스의 공격은 패링할 수 있다.</param>
        public void Add(Telegraph warning, HazardStyle style, Color color, Enemy owner = null) =>
            _items.Add(new Item { Warning = warning, Shape = warning.Shape, Style = style, Color = color, Owner = owner, Left = warning.Duration });

        public void Tick(float dt)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                Item item = _items[i];
                item.Left -= dt;
                _items[i] = item;
                if (item.Left > 0) continue;
                _items.RemoveAt(i);
                Land(item);
            }
        }

        private static void Land(Item item)
        {
            AttackShape shape = item.Shape;
            PlayerController player = Game.Player;
            if (shape.Contains(player.Position, player.HurtRadius))
                player.TryHurt(shape.Kind == ShapeKind.Line ? Vector3.Cross(Vector3.up, shape.Direction) : CombatMath.FlatDirection(player.Position - shape.Origin, Vector3.back), false, item.Owner);
            switch (item.Style)
            {
                case HazardStyle.Beam:
                    Game.Fx.Beam(shape.Origin, shape.Direction, shape.Length, shape.Radius * 2, item.Color);
                    Game.Audio.Play(Sfx.Shoot, 0.8f, 0.1f);
                    Game.Camera.Shake(0.2f);
                    break;
                case HazardStyle.Ring:
                    Game.Fx.Wave(shape.Origin, shape.Inner, shape.Radius, item.Color);
                    Game.Audio.Play(Sfx.Slam, 0.6f, 0.15f);
                    Game.Camera.Shake(0.3f);
                    break;
                case HazardStyle.Sweep:
                    Game.Fx.Beam(shape.Origin, shape.Direction, shape.Length, shape.Radius * 1.6f, item.Color);
                    Game.Audio.Play(Sfx.Shoot, 0.25f, 0.12f);
                    Game.Camera.Shake(0.06f);
                    break;
                case HazardStyle.Tile:
                    Game.Fx.Ring(shape.Origin, shape.Radius * 2.4f, 0.36f, item.Color);
                    Game.Fx.Sparkle(shape.Origin + Vector3.up * 0.3f, item.Color, 5);
                    break;
                case HazardStyle.Curtain:
                    Vector3 side = Vector3.Cross(Vector3.up, shape.Direction);
                    for (int i = -1; i <= 1; i++) Game.Fx.Beam(shape.Origin + side * (shape.Radius * 0.66f * i), shape.Direction, shape.Length, Mathf.Min(1.6f, shape.Radius * 0.6f), item.Color);
                    Game.Audio.Play(Sfx.Shoot, 0.9f, 0.08f);
                    Game.Camera.Shake(0.3f);
                    break;
                case HazardStyle.Flood:
                    Game.Fx.Wave(shape.Origin, shape.Inner, Game.Arena.Radius, item.Color);
                    Game.Screen.Pulse(0.6f);
                    Game.Audio.Play(Sfx.Slam, 1, 0.05f);
                    Game.Camera.Shake(0.45f);
                    break;
                default:
                    Game.Fx.Slam(shape.Origin, shape.Radius, item.Color);
                    Game.Audio.Play(Sfx.Slam, 0.5f, 0.15f);
                    Game.Camera.Shake(0.22f);
                    break;
            }
        }

        public void Clear()
        {
            foreach (Item item in _items) item.Warning.Cancel();
            _items.Clear();
        }
    }
}
