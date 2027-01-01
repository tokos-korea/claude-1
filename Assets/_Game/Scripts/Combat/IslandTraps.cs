using UnityEngine;

namespace Dawn
{
    /// <summary>섬마다 다른 바닥 인장. 일반 전투 중 가장 가까운 인장 하나만 깨어난다.</summary>
    public sealed class IslandTraps
    {
        private readonly ChapterDefinition _chapter;
        private readonly Vector3[] _sockets = new Vector3[4];
        private readonly Transform _eruption;
        private readonly Color _light;
        private float _remaining;
        private float _flash;
        private Telegraph _warning;

        public IslandTraps(ChapterDefinition chapter, Arena arena, MeshKit plates, MeshKit burst, Transform eruption)
        {
            _chapter = chapter;
            _eruption = eruption;
            _light = chapter.style switch
            {
                IslandStyle.Garden => ModelFactory.Rgb("#52F0AD", 0.55f),
                IslandStyle.Dunes => ModelFactory.Rgb("#FFB33C", 0.6f),
                IslandStyle.Frost => ModelFactory.Rgb("#77E6FF", 0.65f),
                IslandStyle.BellTower => ModelFactory.Rgb("#C198FF", 0.6f),
                IslandStyle.Grove => ModelFactory.Rgb("#CAFC64", 0.55f),
                _ => ModelFactory.Rgb("#FF7953", 0.65f)
            };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = Quaternion.Euler(0, 45 + i * 90, 0) * Vector3.forward * (arena.Radius * 0.36f);
                _sockets[i] = p;
                Seal(plates, p + Vector3.up * 0.017f);
            }
            BuildBurst(burst);
            Reset();
        }

        private void Seal(MeshKit mesh, Vector3 p)
        {
            Color rim = ModelFactory.Rgb("#B29360", 0.07f);
            Color inset = ModelFactory.Rgb("#182036");
            mesh.At(p).FlatRing(0, 0.74f, 32, inset);
            mesh.At(p + Vector3.up * 0.006f).FlatRing(0.65f, 0.72f, 32, rim);
            mesh.At(p + Vector3.up * 0.009f).FlatRing(0.52f, 0.54f, 32, _light * 0.65f);
            int rays = _chapter.style switch
            {
                IslandStyle.Garden => 8, IslandStyle.Dunes => 4, IslandStyle.Frost => 6,
                IslandStyle.BellTower => 12, IslandStyle.Grove => 3, _ => 9
            };
            for (int i = 0; i < rays; i++)
            {
                float a = 360f * i / rays;
                Quaternion q = Quaternion.Euler(0, a, 0);
                mesh.At(p + q * new Vector3(0, 0.015f, 0.33f), new Vector3(90, a, 0), new Vector3(1, 1, 0.1f))
                    .Crystal(0.53f / rays, 0.28f, 0.16f, 4, rim, _light * 0.72f);
            }
            mesh.At(p + Vector3.up * 0.021f).FlatRing(0, 0.125f, 8, _light);
        }

        private void BuildBurst(MeshKit kit)
        {
            bool ice = _chapter.style == IslandStyle.Frost;
            bool thorn = _chapter.style == IslandStyle.Garden;
            bool grove = _chapter.style == IslandStyle.Grove;
            if (!ice && !thorn && !grove) return;
            for (int i = 0; i < 13; i++)
            {
                float a = i * 137.5f;
                float r = Mathf.Sqrt(i / 13f) * _chapter.trapRadius * 0.78f;
                Vector3 p = Quaternion.Euler(0, a, 0) * Vector3.forward * r;
                if (grove)
                {
                    kit.At(p + Vector3.up * kit.Random(0.4f, 1.3f)).Crystal(0.12f, 0.48f, 0.12f, 6, _light, Color.white);
                    continue;
                }
                float h = kit.Random(0.65f, 1.75f);
                kit.At(p, new Vector3(ice ? 13 : -17, a, 0))
                    .Crystal(ice ? 0.25f : 0.14f, h, 0.1f, 5, ModelFactory.Rgb(ice ? "#275389" : "#104638"), _light);
            }
        }

        public void Reset()
        {
            _warning?.Cancel();
            _warning = null;
            _remaining = _chapter.trapRecovery * 0.55f;
            _flash = 0;
            _eruption.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (_flash > 0)
            {
                _flash -= dt;
                _eruption.localScale = new Vector3(1, Mathf.Clamp01(_flash * 3), 1);
                if (_flash <= 0) _eruption.gameObject.SetActive(false);
            }
            if (_warning != null)
            {
                if (_warning.Active && _warning.Time + dt < _warning.Duration) return;
                if (_warning.Active && Game.Horde.Alive > 0) Strike(_warning.Shape);
                _warning = null;
                _remaining = _chapter.trapRecovery;
                return;
            }
            _remaining -= dt;
            if (_remaining > 0 || Game.Horde.Alive == 0) return;
            Vector3 player = Game.Player.Position;
            float best = float.MaxValue;
            Vector3 socket = default;
            foreach (var p in _sockets)
            {
                float d = (player - p).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                socket = p;
            }
            float r = _chapter.trapRadius;
            if (best > 4 * r * r || Game.Telegraphs.Danger(player, Game.Player.HurtRadius) > 0) return;
            Vector3 radial = socket.normalized;
            float time = _chapter.trapWarning;
            _warning = _chapter.style switch
            {
                IslandStyle.Dunes => Game.Telegraphs.Line(socket - radial * (r * 3), radial, r * 6, r * 0.52f, time),
                IslandStyle.BellTower => Game.Telegraphs.Ring(socket, r * 0.83f, r * 1.85f, time),
                IslandStyle.Throne => Game.Telegraphs.Line(socket - Vector3.Cross(Vector3.up, radial) * (r * 4),
                    Vector3.Cross(Vector3.up, radial), r * 8, r * 0.68f, time),
                IslandStyle.Grove => Game.Telegraphs.Circle(socket, r * 1.32f, time),
                _ => Game.Telegraphs.Circle(socket, r, time)
            };
            Game.Fx.Sparkle(socket, _light, 5);
        }

        private void Strike(AttackShape shape)
        {
            if (shape.Contains(Game.Player.Position, Game.Player.HurtRadius))
                Game.Player.TryHurt(CombatMath.FlatDirection(Game.Player.Position - shape.Origin, Vector3.back));
            if (shape.Kind == ShapeKind.Line)
                Game.Fx.Beam(shape.Origin, shape.Direction, shape.Length, shape.Radius * 2, _light);
            else if (shape.Kind == ShapeKind.Ring)
                Game.Fx.Wave(shape.Origin, shape.Inner, shape.Radius, _light);
            else
            {
                _eruption.position = shape.Origin;
                _eruption.localScale = Vector3.one;
                _eruption.gameObject.SetActive(true);
                _flash = 0.42f;
                Game.Fx.Ring(shape.Origin, shape.Radius * 2, 0.35f, _light);
            }
            Game.Audio.Play(shape.Kind == ShapeKind.Ring ? Sfx.Bell : Sfx.Slam, 0.42f);
        }
    }
}
