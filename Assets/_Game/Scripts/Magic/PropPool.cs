using System.Collections.Generic;
using UnityEngine;

namespace Dawn
{
    /// <summary>같은 모양을 여러 개 띄울 때 다시 쓰는 물체 묶음.</summary>
    public sealed class PropPool
    {
        private readonly List<Transform> _all = new List<Transform>();
        private readonly Mesh _mesh;
        private readonly Material _material;
        private readonly Transform _root;

        public PropPool(string name, Mesh mesh, Material material, Transform parent)
        {
            _mesh = mesh;
            _material = material;
            _root = new GameObject(name).transform;
            _root.SetParent(parent, false);
        }

        public Transform Take()
        {
            foreach (Transform item in _all)
                if (!item.gameObject.activeSelf)
                {
                    item.gameObject.SetActive(true);
                    return item;
                }
            var go = new GameObject("Prop");
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _all.Add(go.transform);
            return go.transform;
        }

        public static void Return(Transform item) => item.gameObject.SetActive(false);

        public void ReturnAll()
        {
            foreach (Transform item in _all) item.gameObject.SetActive(false);
        }
    }
}
