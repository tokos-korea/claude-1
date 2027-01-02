using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    public sealed class TelegraphSystem
    {
        private static readonly int FillId = Shader.PropertyToID("_Fill");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int ShapeId = Shader.PropertyToID("_Shape");
        private static readonly int AspectId = Shader.PropertyToID("_Aspect");
        private static readonly int InnerId = Shader.PropertyToID("_Inner");

        private readonly List<Telegraph> _items = new List<Telegraph>();
        private readonly Material _source;
        private readonly Mesh _quad = MeshKit.Quad(true);
        private readonly Transform _root;

        public IReadOnlyList<Telegraph> Items => _items;

        public TelegraphSystem(GameConfig config, Transform parent)
        {
            _source = config.telegraph;
            _root = new GameObject("Telegraphs").transform;
            _root.SetParent(parent, false);
        }

        public Telegraph Circle(Vector3 center, float radius, float duration) => Show(AttackShape.Circle(center, radius), duration);
        public Telegraph Ring(Vector3 center, float inner, float outer, float duration) => Show(AttackShape.Ring(center, inner, outer), duration);
        public Telegraph Line(Vector3 origin, Vector3 direction, float length, float halfWidth, float duration) => Show(AttackShape.Line(origin, direction, length, halfWidth), duration);

        private Telegraph Show(AttackShape shape, float duration)
        {
            Telegraph item = Take(duration);
            item.Shape = shape;
            item.Material.SetFloat(ShapeId, (int)shape.Kind);
            Transform t = item.Object.transform;
            if (shape.Kind == ShapeKind.Line)
            {
                item.Material.SetFloat(AspectId, shape.Length / (shape.Radius * 2));
                Vector3 middle = shape.Origin + shape.Direction * (shape.Length / 2);
                t.position = new Vector3(middle.x, 0.075f, middle.z);
                t.rotation = Quaternion.LookRotation(shape.Direction);
                t.localScale = new Vector3(shape.Radius * 2, 1, shape.Length);
                return item;
            }
            item.Material.SetFloat(InnerId, shape.Inner / shape.Radius);
            t.position = new Vector3(shape.Origin.x, 0.07f, shape.Origin.z);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(shape.Radius * 2, 1, shape.Radius * 2);
            return item;
        }

        private Telegraph Take(float duration)
        {
            Telegraph item = null;
            foreach (Telegraph candidate in _items)
                if (!candidate.Active && candidate.Fade <= 0)
                {
                    item = candidate;
                    break;
                }
            if (item == null)
            {
                item = new Telegraph { Object = new GameObject("Telegraph"), Material = new Material(_source) };
                item.Object.transform.SetParent(_root, false);
                item.Object.AddComponent<MeshFilter>().sharedMesh = _quad;
                var renderer = item.Object.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = item.Material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _items.Add(item);
            }
            item.Active = true;
            item.Time = 0;
            item.Fade = 1;
            item.Duration = duration;
            item.Object.SetActive(true);
            return item;
        }

        public void Tick(float dt)
        {
            foreach (Telegraph item in _items)
            {
                if (!item.Object.activeSelf) continue;
                if (item.Active)
                {
                    item.Time += dt;
                    if (item.Time >= item.Duration) item.Active = false;
                }
                else item.Fade -= dt * 7;
                if (item.Fade <= 0)
                {
                    item.Object.SetActive(false);
                    continue;
                }
                item.Material.SetFloat(FillId, Mathf.Clamp01(item.Time / item.Duration));
                item.Material.SetFloat(AlphaId, item.Fade * Mathf.Clamp01(item.Time * 12 + 0.2f));
            }
        }

        public void Clear()
        {
            foreach (Telegraph item in _items)
            {
                item.Active = false;
                item.Fade = 0;
                item.Object.SetActive(false);
            }
        }

        /// <summary>그 자리에 겹친 예고의 위험도. 곧 터질수록 크다.</summary>
        public float Danger(Vector3 point, float margin)
        {
            float danger = 0;
            foreach (Telegraph item in _items)
                if (item.Active && item.Shape.Contains(point, margin)) danger += 1 + 2 * Mathf.Clamp01(1 - item.Left);
            return danger;
        }

        public bool Urgent(Vector3 point, float margin) => Soonest(point, margin) < 0.16f;

        /// <summary>그 자리에 가장 먼저 터질 예고까지 남은 시간. 없으면 아주 큰 수.</summary>
        public float Soonest(Vector3 point, float margin)
        {
            float soonest = float.MaxValue;
            foreach (Telegraph item in _items)
                if (item.Active && item.Left < soonest && item.Shape.Contains(point, margin)) soonest = item.Left;
            return soonest;
        }
    }
}
