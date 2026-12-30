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

        private readonly List<Telegraph> _items = new List<Telegraph>();
        private readonly Material _source;
        private readonly Mesh _quad = MeshKit.Quad(true);
        private readonly Transform _root;

        public TelegraphSystem(GameConfig config, Transform parent)
        {
            _source = config.telegraph;
            _root = new GameObject("Telegraphs").transform;
            _root.SetParent(parent, false);
        }

        public Telegraph Circle(Vector3 center, float radius, float duration)
        {
            Telegraph item = Take(duration);
            item.IsLine = false;
            item.Origin = center;
            item.Radius = radius;
            item.Material.SetFloat(ShapeId, 0);
            Transform t = item.Object.transform;
            t.position = new Vector3(center.x, 0.07f, center.z);
            t.rotation = Quaternion.identity;
            t.localScale = new Vector3(radius * 2, 1, radius * 2);
            return item;
        }

        public Telegraph Line(Vector3 origin, Vector3 direction, float length, float halfWidth, float duration)
        {
            Telegraph item = Take(duration);
            item.IsLine = true;
            item.Origin = origin;
            item.Direction = direction;
            item.Length = length;
            item.Radius = halfWidth;
            item.Material.SetFloat(ShapeId, 1);
            item.Material.SetFloat(AspectId, length / (halfWidth * 2));
            Transform t = item.Object.transform;
            Vector3 middle = origin + direction * (length / 2);
            t.position = new Vector3(middle.x, 0.075f, middle.z);
            t.rotation = Quaternion.LookRotation(direction);
            t.localScale = new Vector3(halfWidth * 2, 1, length);
            return item;
        }

        private Telegraph Take(float duration)
        {
            Telegraph item = null;
            foreach (Telegraph candidate in _items)
                if (!candidate.Active && candidate.Fade <= 0) item = candidate;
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

        public Vector3 Avoid(Vector3 point, float radius)
        {
            Vector3 push = Vector3.zero;
            foreach (Telegraph item in _items)
            {
                if (!item.Active || !item.Contains(point, radius)) continue;
                Vector3 d = point - item.Origin;
                d.y = 0;
                if (item.IsLine)
                {
                    Vector3 side = d - item.Direction * Vector3.Dot(d, item.Direction);
                    push += side.sqrMagnitude > 0.01f ? side.normalized : Vector3.Cross(Vector3.up, item.Direction);
                }
                else push += d.sqrMagnitude > 0.01f ? d.normalized : Vector3.right;
            }
            return push;
        }

        public bool Urgent(Vector3 point, float radius)
        {
            foreach (Telegraph item in _items)
                if (item.Active && item.Left < 0.2f && item.Contains(point, radius)) return true;
            return false;
        }
    }
}
