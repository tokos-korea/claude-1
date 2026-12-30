using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>적이 남기는 빛 조각. 튀어나온 뒤 플레이어에게 날아간다.</summary>
    public sealed class OrbSystem
    {
        private sealed class Orb
        {
            public Transform Transform;
            public Vector3 Position, Velocity;
            public float Age, Delay;
            public bool Active;
        }

        private readonly List<Orb> _orbs = new List<Orb>();
        private readonly Mesh _quad = MeshKit.Quad(false);
        private readonly Material _material;
        private readonly Transform _root;

        public OrbSystem(GameConfig config, Transform parent)
        {
            _material = new Material(config.glowDisc);
            _material.SetColor("_Color", new Color(4.5f, 2.6f, 1, 1));
            _root = new GameObject("Orbs").transform;
            _root.SetParent(parent, false);
        }

        public void Drop(Vector3 position, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Orb orb = null;
                foreach (Orb candidate in _orbs)
                    if (!candidate.Active) { orb = candidate; break; }
                if (orb == null)
                {
                    var go = new GameObject("Orb");
                    go.transform.SetParent(_root, false);
                    go.transform.localScale = Vector3.one * 0.62f;
                    go.AddComponent<MeshFilter>().sharedMesh = _quad;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = _material;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    orb = new Orb { Transform = go.transform };
                    _orbs.Add(orb);
                }
                Vector2 c = Random.insideUnitCircle.normalized * Random.Range(2.5f, 6f);
                orb.Position = position + Vector3.up * 0.6f;
                orb.Velocity = new Vector3(c.x, Random.Range(4f, 7f), c.y);
                orb.Age = 0;
                orb.Delay = Random.Range(0.35f, 0.65f);
                orb.Active = true;
                orb.Transform.gameObject.SetActive(true);
            }
        }

        public void Tick(float dt)
        {
            PlayerStats stats = Game.Config.player;
            Quaternion face = Game.Camera.Camera.transform.rotation;
            Vector3 goal = Game.Player.Position + Vector3.up * 0.9f;
            foreach (Orb orb in _orbs)
            {
                if (!orb.Active) continue;
                orb.Age += dt;
                if (orb.Age < orb.Delay)
                {
                    orb.Velocity += Vector3.down * (16 * dt);
                    orb.Position += orb.Velocity * dt;
                    if (orb.Position.y < 0.3f)
                    {
                        orb.Position.y = 0.3f;
                        orb.Velocity.y = Mathf.Abs(orb.Velocity.y) * 0.4f;
                    }
                }
                else
                {
                    float speed = stats.orbSpeed * Mathf.Clamp01((orb.Age - orb.Delay) * 2.2f + 0.15f);
                    orb.Position = Vector3.MoveTowards(orb.Position, goal, speed * dt);
                    if ((orb.Position - goal).sqrMagnitude < stats.orbPickupRadius * stats.orbPickupRadius)
                    {
                        orb.Active = false;
                        orb.Transform.gameObject.SetActive(false);
                        Game.Player.CollectOrb();
                        continue;
                    }
                }
                orb.Transform.SetPositionAndRotation(orb.Position, face);
            }
        }

        public void Clear()
        {
            foreach (Orb orb in _orbs)
            {
                orb.Active = false;
                orb.Transform.gameObject.SetActive(false);
            }
        }
    }
}
