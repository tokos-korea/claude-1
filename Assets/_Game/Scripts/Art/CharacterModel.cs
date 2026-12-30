using UnityEngine;

namespace Dawn
{
    /// <summary>캐릭터의 움직이는 부위와 재질을 묶는다. 번쩍임과 사라짐은 재질 하나로 처리한다.</summary>
    public sealed class CharacterModel
    {
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        public readonly Transform Root;
        public readonly Material Material;
        public Transform Body;
        public Transform Head;
        public Transform Weapon;
        public Transform LeftArm;
        public Transform RightArm;
        public Transform Halo;
        public Transform[] Shards = System.Array.Empty<Transform>();
        public float Height = 1.6f;

        public CharacterModel(string name, Transform parent, Material source, Color rim)
        {
            Root = new GameObject(name).transform;
            Root.SetParent(parent, false);
            Material = new Material(source);
            Material.SetColor(RimColorId, rim);
        }

        public Transform Pivot(string name, Transform parent, Vector3 position)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        public void SetFlash(float value) => Material.SetFloat(FlashId, value);
        public void SetDissolve(float value) => Material.SetFloat(DissolveId, value);

        public void Destroy()
        {
            foreach (MeshFilter filter in Root.GetComponentsInChildren<MeshFilter>()) Object.Destroy(filter.sharedMesh);
            Object.Destroy(Material);
            Object.Destroy(Root.gameObject);
        }
    }
}
