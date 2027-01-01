using UnityEngine;
using UnityEngine.Rendering;

namespace Dawn
{
    /// <summary>캐릭터의 움직이는 부위와 재질을 묶는다. 번쩍임과 사라짐은 재질 하나로 처리한다.</summary>
    public sealed class CharacterModel
    {
        private static readonly int FlashId = Shader.PropertyToID("_Flash");
        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int SourceId = Shader.PropertyToID("_SrcBlend");
        private static readonly int TargetId = Shader.PropertyToID("_DstBlend");

        private readonly Color _flashColor;
        private Color _shownFlash;
        private float _alpha = 1;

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
            _flashColor = _shownFlash = Material.GetColor(FlashColorId);
        }

        public Transform Pivot(string name, Transform parent, Vector3 position)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            return pivot;
        }

        /// <param name="color">비우면 원래 번쩍임 색을 쓴다.</param>
        public void SetFlash(float value, Color? color = null)
        {
            Material.SetFloat(FlashId, value);
            Color goal = color ?? _flashColor;
            if (goal == _shownFlash) return;
            _shownFlash = goal;
            Material.SetColor(FlashColorId, goal);
        }

        /// <summary>1보다 작으면 뒤가 비친다. 바닥보다 나중에 그려야 하므로 그리는 순서도 바꾼다.</summary>
        public void SetAlpha(float alpha)
        {
            if (Mathf.Approximately(alpha, _alpha)) return;
            _alpha = alpha;
            bool clear = alpha < 1;
            Material.SetFloat(AlphaId, alpha);
            Material.SetFloat(SourceId, (float)(clear ? BlendMode.SrcAlpha : BlendMode.One));
            Material.SetFloat(TargetId, (float)(clear ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
            Material.renderQueue = clear ? (int)RenderQueue.Transparent - 100 : -1;
        }

        public void SetDissolve(float value) => Material.SetFloat(DissolveId, value);

        public void Destroy()
        {
            foreach (MeshFilter filter in Root.GetComponentsInChildren<MeshFilter>()) Object.Destroy(filter.sharedMesh);
            Object.Destroy(Material);
            Object.Destroy(Root.gameObject);
        }
    }
}
