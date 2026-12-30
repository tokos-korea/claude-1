using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    public enum HazardStyle { Slam, Beam, Ring }

    /// <summary>예고가 다 차면 터지는 공격. 때린 적이 다른 행동을 하는 동안에도 스스로 이어진다.</summary>
    public sealed class HazardSystem
    {
        private struct Item
        {
            public Telegraph Warning;
            public AttackShape Shape;
            public HazardStyle Style;
            public Color Color;
            public float Left;
        }

        private readonly List<Item> _items = new List<Item>();

        public void Add(Telegraph warning, HazardStyle style, Color color) =>
            _items.Add(new Item { Warning = warning, Shape = warning.Shape, Style = style, Color = color, Left = warning.Duration });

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
                player.TryHurt(shape.Kind == ShapeKind.Line ? Vector3.Cross(Vector3.up, shape.Direction) : CombatMath.FlatDirection(player.Position - shape.Origin, Vector3.back));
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
