using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dawn
{
    /// <summary>
    /// 각진 저폴리 메시를 조립한다. 색은 정점 색에 넣고, 알파는 발광 세기로 쓴다.
    /// 볼록한 조각은 중심점을 기준으로 면 방향을 자동으로 맞춘다.
    /// </summary>
    public sealed class MeshKit
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _indices = new List<int>();
        private readonly System.Random _random;

        public Matrix4x4 Transform = Matrix4x4.identity;
        /// <summary>면마다 밝기를 조금씩 다르게 하는 정도.</summary>
        public float Variation = 0.07f;

        public MeshKit(int seed = 1) => _random = new System.Random(seed);

        public float Random(float min, float max) => Mathf.Lerp(min, max, (float)_random.NextDouble());

        public MeshKit At(Vector3 position, Vector3 euler = default, Vector3? scale = null)
        {
            Transform = Matrix4x4.TRS(position, Quaternion.Euler(euler), scale ?? Vector3.one);
            return this;
        }

        public void Face(Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 center)
        {
            a = Transform.MultiplyPoint3x4(a);
            b = Transform.MultiplyPoint3x4(b);
            c = Transform.MultiplyPoint3x4(c);
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(n, (a + b + c) / 3 - Transform.MultiplyPoint3x4(center)) < 0)
            {
                (b, c) = (c, b);
                n = -n;
            }
            Push(a, b, c, n.normalized, Vary(color), Vector3.zero);
        }

        private void Push(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Color color, Vector3 sway)
        {
            int i = _vertices.Count;
            _vertices.Add(a);
            _vertices.Add(b);
            _vertices.Add(c);
            for (int k = 0; k < 3; k++)
            {
                _normals.Add(n);
                _colors.Add(color);
                _uvs.Add(new Vector2(sway[k], 0));
                _indices.Add(i + k);
            }
        }

        private Color Vary(Color color)
        {
            Color linear = color.linear;
            float v = 1 + Random(-Variation, Variation);
            return new Color(linear.r * v, linear.g * v, linear.b * v, color.a);
        }

        /// <summary>(반지름, 높이) 윤곽을 세로축으로 돌린 모양.</summary>
        public MeshKit Lathe(Vector2[] profile, int sides, Color color, float jitter = 0, Color? top = null)
        {
            var rings = new Vector3[profile.Length, sides];
            for (int y = 0; y < profile.Length; y++)
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + (jitter > 0 ? (y % 2) * 0.5f : 0)) / sides * Mathf.PI * 2;
                    float r = profile[y].x * (1 + Random(-Mathf.Abs(jitter), Mathf.Abs(jitter)));
                    rings[y, s] = new Vector3(Mathf.Cos(a) * r, profile[y].y, Mathf.Sin(a) * r);
                }
            for (int y = 0; y < profile.Length - 1; y++)
            {
                Color c = Color.Lerp(color, top ?? color, y / Mathf.Max(1f, profile.Length - 2f));
                var center = new Vector3(0, (profile[y].y + profile[y + 1].y) / 2, 0);
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Face(rings[y, s], rings[y + 1, s], rings[y + 1, n], c, center);
                    Face(rings[y, s], rings[y + 1, n], rings[y, n], c, center);
                }
            }
            Cap(rings, 0, profile[0].y, sides, color, -1);
            Cap(rings, profile.Length - 1, profile[^1].y, sides, top ?? color, 1);
            return this;
        }

        private void Cap(Vector3[,] rings, int row, float y, int sides, Color color, float direction)
        {
            var middle = new Vector3(0, y, 0);
            float variation = Variation;
            float shade = 1 + Random(-variation, variation);
            color = new Color(color.r * shade, color.g * shade, color.b * shade, color.a);
            Variation = 0;
            for (int s = 0; s < sides; s++)
                Face(middle, rings[row, s], rings[row, (s + 1) % sides], color, middle - Vector3.up * direction);
            Variation = variation;
        }

        public MeshKit Box(Vector3 size, Color color, float taper = 1)
        {
            Vector3 h = size / 2;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float t = (i & 2) != 0 ? taper : 1;
                p[i] = new Vector3((i & 1) != 0 ? h.x * t : -h.x * t, (i & 2) != 0 ? h.y : -h.y, (i & 4) != 0 ? h.z * t : -h.z * t);
            }
            QuadFace(p[0], p[1], p[3], p[2], color);
            QuadFace(p[4], p[5], p[7], p[6], color);
            QuadFace(p[0], p[4], p[6], p[2], color);
            QuadFace(p[1], p[5], p[7], p[3], color);
            QuadFace(p[2], p[3], p[7], p[6], color);
            QuadFace(p[0], p[1], p[5], p[4], color);
            return this;
        }

        private void QuadFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Face(a, b, c, color, Vector3.zero);
            Face(a, c, d, color, Vector3.zero);
        }

        /// <summary>위아래가 뾰족한 결정.</summary>
        public MeshKit Crystal(float radius, float up, float down, int sides, Color color, Color? tip = null)
        {
            Color tipColor = tip ?? color;
            for (int s = 0; s < sides; s++)
            {
                float a = s / (float)sides * Mathf.PI * 2;
                float b = (s + 1) / (float)sides * Mathf.PI * 2;
                var pa = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
                var pb = new Vector3(Mathf.Cos(b) * radius, 0, Mathf.Sin(b) * radius);
                Face(pa, pb, Vector3.up * up, tipColor, Vector3.zero);
                Face(pa, pb, Vector3.down * down, color, Vector3.zero);
            }
            return this;
        }

        /// <summary>울퉁불퉁한 덩어리.</summary>
        public MeshKit Prism(float radius, float height, Color baseColor, Color tip)
        {
            const int sides = 6;
            var center = Vector3.up * (height * 0.36f);
            var apex = Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Quaternion.Euler(0, i * 60, 0) * Vector3.forward * radius;
                Vector3 b = Quaternion.Euler(0, (i + 1) * 60, 0) * Vector3.forward * radius;
                Vector3 c = a * 0.72f + apex * (i % 2 == 0 ? 0.57f : 0.73f);
                Vector3 d = b * 0.72f + apex * (i % 2 == 0 ? 0.73f : 0.57f);
                a += Vector3.down * 0.28f;
                b += Vector3.down * 0.28f;
                float shade = 0.25f + (i % 3) * 0.15f;
                Face(a, b, c, Color.Lerp(baseColor, tip, shade), center);
                Face(b, d, c, Color.Lerp(baseColor, tip, shade + 0.21f), center);
                Face(c, d, apex, Color.Lerp(tip, new Color(1, 1, 1, 0.12f), 0.08f * (i % 3)), center);
            }
            return this;
        }

        public MeshKit Rock(Vector3 radius, Color color, float jitter = 0.18f, int sides = 7)
        {
            const int rows = 4;
            var p = new Vector3[rows, sides];
            for (int y = 0; y < rows; y++)
            {
                float v = Mathf.Lerp(-0.72f, 0.72f, y / (rows - 1f));
                float ring = Mathf.Sqrt(1 - v * v);
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + y * 0.5f) / sides * Mathf.PI * 2;
                    float k = 1 + Random(-jitter, jitter);
                    p[y, s] = Vector3.Scale(new Vector3(Mathf.Cos(a) * ring, v, Mathf.Sin(a) * ring) * k, radius);
                }
            }
            Vector3 top = Vector3.up * radius.y * (1 + Random(-jitter, jitter) * 0.4f);
            Vector3 bottom = Vector3.down * radius.y;
            for (int s = 0; s < sides; s++)
            {
                int n = (s + 1) % sides;
                for (int y = 0; y < rows - 1; y++)
                {
                    Face(p[y, s], p[y + 1, s], p[y + 1, n], color, Vector3.zero);
                    Face(p[y, s], p[y + 1, n], p[y, n], color, Vector3.zero);
                }
                Face(p[rows - 1, s], p[rows - 1, n], top, color, Vector3.zero);
                Face(p[0, s], p[0, n], bottom, color, Vector3.zero);
            }
            return this;
        }

        /// <summary>납작한 칼날. +Z 방향으로 뻗는다.</summary>
        public MeshKit Blade(float width, float length, float thickness, Color body, Color edge)
        {
            var root = new Vector3(0, 0, 0);
            var tip = new Vector3(0, 0, length);
            var left = new Vector3(-width / 2, 0, length * 0.12f);
            var right = new Vector3(width / 2, 0, length * 0.12f);
            var leftTop = new Vector3(-width / 2, 0, length * 0.72f);
            var rightTop = new Vector3(width / 2, 0, length * 0.72f);
            var center = new Vector3(0, 0, length * 0.45f);
            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 ridge = center + Vector3.up * thickness * side;
                Face(root, left, ridge, body, center);
                Face(root, right, ridge, body, center);
                Face(left, leftTop, ridge, edge, center);
                Face(right, rightTop, ridge, edge, center);
                Face(leftTop, tip, ridge, edge, center);
                Face(rightTop, tip, ridge, edge, center);
            }
            return this;
        }

        /// <summary>바닥에 눕힌 고리.</summary>
        public MeshKit FlatRing(float inner, float outer, int segments, Color color, float from = 0, float to = 360)
        {
            var below = Vector3.down;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)segments) * Mathf.Deg2Rad;
                float b = Mathf.Lerp(from, to, (i + 1) / (float)segments) * Mathf.Deg2Rad;
                Vector3 pa = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 pb = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                Face(pa * inner, pa * outer, pb * outer, color, (pa + pb) / 2 * outer + below);
                Face(pa * inner, pb * outer, pb * inner, color, (pa + pb) / 2 * inner + below);
            }
            return this;
        }

        /// <summary>두께가 있는 세운 고리. XY 평면.</summary>
        public MeshKit Torus(float radius, float thickness, int segments, Color color, float from = 0, float to = 360)
        {
            const int sides = 4;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)segments) * Mathf.Deg2Rad;
                float b = Mathf.Lerp(from, to, (i + 1) / (float)segments) * Mathf.Deg2Rad;
                var da = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                var db = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0);
                Vector3 center = (da + db) / 2 * radius;
                for (int s = 0; s < sides; s++)
                {
                    float u = s / (float)sides * Mathf.PI * 2;
                    float v = (s + 1) / (float)sides * Mathf.PI * 2;
                    Vector3 Point(Vector3 d, float angle) => d * (radius + Mathf.Cos(angle) * thickness) + Vector3.forward * (Mathf.Sin(angle) * thickness);
                    Face(Point(da, u), Point(db, u), Point(db, v), color, center);
                    Face(Point(da, u), Point(db, v), Point(da, v), color, center);
                }
            }
            return this;
        }

        /// <summary>바람에 흔들리는 풀잎. 끝으로 갈수록 많이 흔들린다.</summary>
        public MeshKit GrassBlade(Vector3 position, float height, float width, float angle, Color root, Color tip)
        {
            Vector3 side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * width;
            Vector3 lean = new Vector3(-side.z, 0, side.x) * Random(0.5f, 2.5f);
            Vector3 top = position + Vector3.up * height + lean;
            Color color = Color.Lerp(root, tip, Random(0.2f, 1f));
            Vector3 up = (Vector3.up + lean * 0.4f).normalized;
            Push(position - side, top, position + side, up, Vary(color), new Vector3(0, 1, 0));
            Push(position + side, top, position - side, up, Vary(color), new Vector3(0, 1, 0));
            return this;
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (_vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public GameObject Spawn(string name, Transform parent, Material material, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Build(name);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        public static Mesh Quad(bool flat)
        {
            var mesh = new Mesh { name = flat ? "FlatQuad" : "Quad" };
            Vector3 P(float x, float y) => flat ? new Vector3(x, 0, y) : new Vector3(x, y, 0);
            mesh.vertices = new[] { P(-0.5f, -0.5f), P(-0.5f, 0.5f), P(0.5f, 0.5f), P(0.5f, -0.5f) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh SlashArc(float degrees, float inner, float outer)
        {
            int segments = Mathf.Max(8, Mathf.RoundToInt(degrees / 7));
            var vertices = new Vector3[(segments + 1) * 2];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[segments * 6];
            for (int i = 0; i <= segments; i++)
            {
                float t = i / (float)segments;
                float a = Mathf.Lerp(-degrees / 2, degrees / 2, t) * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                float thin = Mathf.Lerp(0.88f, inner, Mathf.Sin(t * Mathf.PI));
                vertices[i * 2] = d * outer * thin;
                vertices[i * 2 + 1] = d * outer;
                uvs[i * 2] = new Vector2(t, 0);
                uvs[i * 2 + 1] = new Vector2(t, 1);
                if (i == segments) continue;
                int k = i * 6;
                triangles[k] = i * 2;
                triangles[k + 1] = i * 2 + 1;
                triangles[k + 2] = i * 2 + 3;
                triangles[k + 3] = i * 2;
                triangles[k + 4] = i * 2 + 3;
                triangles[k + 5] = i * 2 + 2;
            }
            var mesh = new Mesh { name = "SlashArc", vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
