using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>적의 탄. 검으로 베면 사라진다.</summary>
    public sealed class ProjectileSystem
    {
        private sealed class Shot
        {
            public GameObject Object;
            public Transform Core;
            public Transform Glow;
            public Vector3 Position, Velocity;
            public float Life, Trail;
            public bool Active;
            public Enemy Owner;
        }

        private const float Radius = 0.3f;
        private static readonly Color ShotColor = new Color(1, 0.36f, 0.55f);

        private readonly List<Shot> _shots = new List<Shot>();
        private readonly GameConfig _config;
        private readonly Mesh _core = new MeshKit(4).Crystal(0.2f, 0.34f, 0.34f, 5, new Color(1, 0.55f, 0.7f, 1)).Build("Shot");
        private readonly Mesh _quad = MeshKit.Quad(false);
        private readonly Material _glowMaterial;
        private readonly Transform _root;

        public ProjectileSystem(GameConfig config, Transform parent)
        {
            _config = config;
            _glowMaterial = new Material(config.glowDisc);
            _glowMaterial.SetColor("_Color", new Color(3.2f, 0.7f, 1.3f, 1));
            _root = new GameObject("Projectiles").transform;
            _root.SetParent(parent, false);
        }

        public const float LaneWidth = Radius;

        /// <param name="range">예고선의 길이. 그보다 멀리 날아가지 않는다.</param>
        /// <param name="owner">쏜 적. 보스의 탄은 패링할 수 있다.</param>
        public void Fire(Vector3 position, Vector3 velocity, float range, Enemy owner = null)
        {
            Shot shot = null;
            foreach (Shot candidate in _shots)
                if (!candidate.Active) { shot = candidate; break; }
            if (shot == null)
            {
                shot = new Shot { Object = new GameObject("Shot") };
                shot.Object.transform.SetParent(_root, false);
                shot.Core = Part(shot.Object, "Core", _core, _config.toon);
                shot.Core.localRotation = Quaternion.Euler(90, 0, 0);
                shot.Glow = Part(shot.Object, "Glow", _quad, _glowMaterial);
                shot.Glow.localScale = Vector3.one * 1.6f;
                _shots.Add(shot);
            }
            position.y = 0.95f;
            shot.Position = position;
            shot.Velocity = velocity;
            shot.Life = range / Mathf.Max(0.1f, velocity.magnitude);
            shot.Active = true;
            shot.Owner = owner;
            shot.Object.transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            shot.Object.SetActive(true);
        }

        private static Transform Part(GameObject parent, string name, Mesh mesh, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return part.transform;
        }

        public void Tick(float dt)
        {
            Quaternion face = Game.Camera.Camera.transform.rotation;
            PlayerController player = Game.Player;
            foreach (Shot shot in _shots)
            {
                if (!shot.Active) continue;
                shot.Position += shot.Velocity * dt;
                shot.Life -= dt;
                shot.Object.transform.position = shot.Position;
                shot.Core.Rotate(0, 500 * dt, 0, Space.Self);
                shot.Glow.rotation = face;
                shot.Trail -= dt;
                if (shot.Trail <= 0)
                {
                    shot.Trail = 0.045f;
                    Game.Fx.Trail(shot.Position, ShotColor * 0.6f, 0.62f, 0.26f);
                }

                Vector3 flat = shot.Position;
                flat.y = 0;
                if (shot.Life <= 0 || flat.magnitude > Game.Arena.Radius + 4 || Game.Arena.Hits(flat, 0.05f))
                {
                    Pop(shot);
                    continue;
                }
                Vector3 d = flat - player.Position;
                float reach = Radius + player.HurtRadius;
                if (d.x * d.x + d.z * d.z < reach * reach && player.TryHurt(shot.Velocity.normalized, false, shot.Owner)) Pop(shot);
            }
        }

        private static void Pop(Shot shot)
        {
            shot.Active = false;
            shot.Object.SetActive(false);
            Game.Fx.Sparkle(shot.Position, ShotColor, 5);
        }

        public int Cut(Vector3 origin, Vector3 direction, float range, float arc)
        {
            int cut = 0;
            foreach (Shot shot in _shots)
            {
                if (!shot.Active || !CombatMath.InArc(origin, direction, range, arc, shot.Position, Radius)) continue;
                Pop(shot);
                cut++;
            }
            return cut;
        }

        public void Clear()
        {
            foreach (Shot shot in _shots)
            {
                if (!shot.Active) continue;
                Pop(shot);
            }
        }

        /// <summary>곧 그 자리를 지나갈 탄의 위험도.</summary>
        public float Danger(Vector3 point, float margin)
        {
            float danger = 0;
            foreach (Shot shot in _shots)
            {
                if (!shot.Active) continue;
                Vector3 to = point - shot.Position;
                to.y = 0;
                Vector3 v = shot.Velocity.normalized;
                float ahead = Vector3.Dot(to, v);
                if (ahead < -0.4f || ahead > 4) continue;
                if ((to - v * ahead).magnitude < Radius + margin) danger += 1 + (4 - ahead) * 0.4f;
            }
            return danger;
        }

        public bool Urgent(Vector3 point, float margin)
        {
            foreach (Shot shot in _shots)
                if (shot.Active && CombatMath.Flat(shot.Position - point).magnitude < Radius + margin + 0.9f) return true;
            return false;
        }
    }
}
