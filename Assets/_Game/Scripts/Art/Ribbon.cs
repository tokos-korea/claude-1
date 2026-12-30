using UnityEngine;

namespace Dawn
{
    /// <summary>움직임을 따라 휘날리는 천. 점을 이어 당기는 방식이라 물리 엔진이 필요 없다.</summary>
    public sealed class Ribbon
    {
        private readonly Transform _anchor;
        private readonly Vector3 _offset;
        private readonly Vector3[] _points;
        private readonly Vector3[] _previous;
        private readonly Vector3[] _vertices;
        private readonly Vector3[] _normals;
        private readonly float _segment;
        private readonly float _width;
        private readonly Mesh _mesh;
        private readonly GameObject _object;

        public Ribbon(Transform anchor, Vector3 offset, int points, float length, float width, Color root, Color tip, Material material)
        {
            _anchor = anchor;
            _offset = offset;
            _points = new Vector3[points];
            _previous = new Vector3[points];
            _vertices = new Vector3[points * 4];
            _normals = new Vector3[points * 4];
            _segment = length / (points - 1);
            _width = width;
            Snap();

            var colors = new Color[points * 4];
            var triangles = new int[(points - 1) * 12];
            for (int i = 0; i < points; i++)
            {
                Color c = Color.Lerp(root, tip, i / (points - 1f)).linear;
                c.a = Mathf.Lerp(root.a, tip.a, i / (points - 1f));
                for (int k = 0; k < 4; k++) colors[i * 4 + k] = c;
                if (i == points - 1) continue;
                int t = i * 12, v = i * 4;
                triangles[t] = v; triangles[t + 1] = v + 4; triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 4; triangles[t + 5] = v + 5;
                triangles[t + 6] = v + 2; triangles[t + 7] = v + 3; triangles[t + 8] = v + 6;
                triangles[t + 9] = v + 3; triangles[t + 10] = v + 7; triangles[t + 11] = v + 6;
            }
            _mesh = new Mesh { name = "Ribbon" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.colors = colors;
            _mesh.uv = new Vector2[points * 4];
            _mesh.triangles = triangles;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);

            _object = new GameObject("Ribbon");
            _object.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _object.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        public void Snap()
        {
            Vector3 origin = _anchor.TransformPoint(_offset);
            for (int i = 0; i < _points.Length; i++)
                _points[i] = _previous[i] = origin - _anchor.forward * (_segment * i);
        }

        public void SetVisible(bool visible) => _object.SetActive(visible);

        public void Tick(float dt)
        {
            if (dt <= 0) return;
            _points[0] = _anchor.TransformPoint(_offset);
            float time = Time.time;
            for (int i = 1; i < _points.Length; i++)
            {
                Vector3 velocity = Vector3.ClampMagnitude(_points[i] - _previous[i], 0.6f) * 0.88f;
                _previous[i] = _points[i];
                float flutter = Mathf.Sin(time * 6.5f - i * 0.75f) * 3.2f + Mathf.Sin(time * 2.7f + i) * 2;
                Vector3 wind = new Vector3(3.6f, 1.1f + flutter * 0.35f, -2.4f + flutter * 0.5f) + _anchor.right * flutter;
                _points[i] += velocity + (wind + Vector3.down * 6.5f) * (dt * dt * 8);
            }
            for (int pass = 0; pass < 3; pass++)
                for (int i = 1; i < _points.Length; i++)
                {
                    Vector3 d = _points[i] - _points[i - 1];
                    float length = Mathf.Max(d.magnitude, 0.0001f);
                    _points[i] = _points[i - 1] + d * (_segment / length);
                    if (_points[i].y < 0.12f) _points[i].y = 0.12f;
                }
            Rebuild();
        }

        private void Rebuild()
        {
            for (int i = 0; i < _points.Length; i++)
            {
                Vector3 along = i < _points.Length - 1 ? _points[i + 1] - _points[i] : _points[i] - _points[i - 1];
                Vector3 side = Vector3.Cross(along, Vector3.up).normalized;
                if (side.sqrMagnitude < 0.01f) side = _anchor.right;
                Vector3 normal = Vector3.Cross(side, along).normalized;
                if (normal.y < 0) normal = -normal;
                float half = _width * 0.5f * Mathf.Lerp(1, 0.45f, i / (_points.Length - 1f));
                int v = i * 4;
                _vertices[v] = _vertices[v + 2] = _points[i] - side * half;
                _vertices[v + 1] = _vertices[v + 3] = _points[i] + side * half;
                _normals[v] = _normals[v + 1] = _normals[v + 2] = _normals[v + 3] = normal;
            }
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
        }

        public void Destroy()
        {
            Object.Destroy(_mesh);
            Object.Destroy(_object);
        }
    }
}
